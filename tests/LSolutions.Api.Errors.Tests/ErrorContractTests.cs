using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using LSolutions.Api.Errors.Tests.Infrastructure;
using LSolutions.Api.Errors.Tests.TestApi;
using LSolutions.Errors;

namespace LSolutions.Api.Errors.Tests;

/// <summary>
///     Every error path returns the same ApiError contract. Runs once per host JSON setup (see the subclasses).
/// </summary>
public abstract class ErrorContractTests(TestApp app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private HttpClient Client => app.Client;

    [Fact]
    public async Task FluentValidation_failure_is_400_problem_json_with_field_codes_and_args()
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync(
            "/test/validate", new { name = (string?)null, code = "TOO-LONG" }, Ct);

        JsonElement error = await ErrorAssert.IsApiErrorAsync(
            response, HttpStatusCode.BadRequest, CommonErrorCodes.ValidationFailed);
        JsonElement errors = error.GetProperty("errors");

        // A null non-nullable Name (it reaches the model with Newtonsoft's default null handling) must get
        // FluentValidation's code, not the implicit [Required]'s "invalid".
        Assert.Equal("NotEmptyValidator", errors.GetProperty("name")[0].GetProperty("code").GetString());

        JsonElement codeError = errors.GetProperty("code")[0];
        Assert.Equal("MaximumLengthValidator", codeError.GetProperty("code").GetString());
        Assert.Equal(5, codeError.GetProperty("args").GetProperty("maxLength").GetInt32());

        Assert.False(error.TryGetProperty("args", out _));
    }

    [Fact]
    public async Task Failures_of_whole_request_rules_are_keyed_request()
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync(
            "/test/validate", new { name = "Sokol", count = -2 }, Ct);

        JsonElement error = await ErrorAssert.IsApiErrorAsync(
            response, HttpStatusCode.BadRequest, CommonErrorCodes.ValidationFailed);
        JsonElement errors = error.GetProperty("errors");

        // One from a rule with an empty property name, one from a failure with a null property name.
        string[] codes = errors.GetProperty("request").EnumerateArray()
            .Select(fieldError => fieldError.GetProperty("code").GetString()!)
            .ToArray();
        Assert.Equal(["PredicateValidator", "test.no_property"], codes);
        Assert.Single(errors.EnumerateObject());
    }

    [Fact]
    public async Task Malformed_json_is_400_problem_json()
    {
        using StringContent body = new("{ \"name\": ", Encoding.UTF8, "application/json");

        HttpResponseMessage response = await Client.PostAsync("/test/validate", body, Ct);

        JsonElement error = await ErrorAssert.IsApiErrorAsync(
            response, HttpStatusCode.BadRequest, CommonErrorCodes.ValidationFailed);
        Assert.Equal(ModelStateCode, FirstFieldError(error).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Wrong_value_type_is_400_with_the_field_marked_invalid()
    {
        using StringContent body = new("{ \"name\": \"Sokol\", \"count\": \"many\" }", Encoding.UTF8,
            "application/json");

        HttpResponseMessage response = await Client.PostAsync("/test/validate", body, Ct);

        JsonElement error = await ErrorAssert.IsApiErrorAsync(
            response, HttpStatusCode.BadRequest, CommonErrorCodes.ValidationFailed);
        Assert.Equal(ModelStateCode, error.GetProperty("errors").GetProperty("count")[0].GetProperty("code").GetString());
    }

    [Fact]
    public async Task Valid_request_passes()
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync("/test/validate", new { name = "Sokol" }, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task NotFoundException_is_404_with_camelCase_args()
    {
        HttpResponseMessage response = await Client.GetAsync("/test/not-found/42", Ct);

        JsonElement error = await ErrorAssert.IsApiErrorAsync(response, HttpStatusCode.NotFound, CommonErrorCodes.NotFound);
        Assert.Equal(42, error.GetProperty("args").GetProperty("id").GetInt32());
        Assert.False(error.TryGetProperty("errors", out _));
    }

    [Fact]
    public async Task ConflictException_is_409_with_enum_args_as_names_and_null_args_dropped()
    {
        HttpResponseMessage response = await Client.GetAsync("/test/conflict", Ct);

        JsonElement error = await ErrorAssert.IsApiErrorAsync(response, HttpStatusCode.Conflict, "test.name_taken");
        JsonElement args = error.GetProperty("args");
        Assert.Equal("Sokol", args.GetProperty("name").GetString());
        Assert.Equal("Monday", args.GetProperty("day").GetString());
        Assert.False(args.TryGetProperty("note", out _));
    }

    [Fact]
    public async Task UpstreamServiceException_is_502_without_the_inner_message()
    {
        HttpResponseMessage response = await Client.GetAsync("/test/upstream", Ct);

        await ErrorAssert.IsApiErrorAsync(response, HttpStatusCode.BadGateway, "test.upstream_failed");
        await AssertNoSecretAsync(response);
    }

    [Fact]
    public async Task Unhandled_HttpRequestException_is_502_upstream_unavailable_without_the_message()
    {
        HttpResponseMessage response = await Client.GetAsync("/test/http-request", Ct);

        await ErrorAssert.IsApiErrorAsync(response, HttpStatusCode.BadGateway, CommonErrorCodes.UpstreamUnavailable);
        await AssertNoSecretAsync(response);
    }

    [Fact]
    public async Task Unexpected_exception_is_500_without_the_message()
    {
        HttpResponseMessage response = await Client.GetAsync("/test/boom", Ct);

        await ErrorAssert.IsApiErrorAsync(response, HttpStatusCode.InternalServerError, CommonErrorCodes.Unexpected);
        await AssertNoSecretAsync(response);
    }

    [Fact]
    public async Task Anonymous_request_to_a_protected_endpoint_is_401_with_the_challenge_header()
    {
        HttpResponseMessage response = await Client.GetAsync("/test/protected", Ct);

        await ErrorAssert.IsApiErrorAsync(response, HttpStatusCode.Unauthorized, CommonErrorCodes.Unauthorized);
        Assert.Contains(TestAuthHandler.SchemeName, response.Headers.WwwAuthenticate.ToString());
    }

    [Fact]
    public async Task Missing_role_is_403()
    {
        using HttpRequestMessage request = new(HttpMethod.Get, "/test/admin");
        request.Headers.Add(TestAuthHandler.RolesHeader, "user");

        HttpResponseMessage response = await Client.SendAsync(request, Ct);

        await ErrorAssert.IsApiErrorAsync(response, HttpStatusCode.Forbidden, CommonErrorCodes.Forbidden);
    }

    [Fact]
    public async Task A_challenge_that_redirects_is_left_as_the_scheme_wrote_it()
    {
        HttpResponseMessage response = await Client.GetAsync("/test/redirect-login", Ct);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(RedirectAuthHandler.LoginPath, response.Headers.Location?.OriginalString);
        Assert.Empty(await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Unknown_route_is_404_not_found()
    {
        HttpResponseMessage response = await Client.GetAsync("/test/does-not-exist", Ct);

        await ErrorAssert.IsApiErrorAsync(response, HttpStatusCode.NotFound, CommonErrorCodes.NotFound);
    }

    [Fact]
    public async Task Wrong_method_is_405_method_not_allowed()
    {
        HttpResponseMessage response = await Client.GetAsync("/test/validate", Ct);

        await ErrorAssert.IsApiErrorAsync(response, HttpStatusCode.MethodNotAllowed, CommonErrorCodes.MethodNotAllowed);
    }

    [Fact]
    public async Task Wrong_content_type_is_415_unsupported_media_type()
    {
        using StringContent body = new("name=Sokol", Encoding.UTF8, "text/plain");

        HttpResponseMessage response = await Client.PostAsync("/test/validate", body, Ct);

        await ErrorAssert.IsApiErrorAsync(
            response, HttpStatusCode.UnsupportedMediaType, CommonErrorCodes.UnsupportedMediaType);
    }

    [Fact]
    public async Task Bodiless_NotFound_result_gets_an_ApiError_body()
    {
        HttpResponseMessage response = await Client.GetAsync("/test/result-not-found", Ct);

        await ErrorAssert.IsApiErrorAsync(response, HttpStatusCode.NotFound, CommonErrorCodes.NotFound);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, CommonErrorCodes.TooManyRequests)]
    [InlineData(HttpStatusCode.ServiceUnavailable, CommonErrorCodes.ServiceUnavailable)]
    public async Task Bodiless_rejection_gets_its_own_code(HttpStatusCode status, string code)
    {
        HttpResponseMessage response = await Client.GetAsync($"/test/result-status/{(int)status}", Ct);

        await ErrorAssert.IsApiErrorAsync(response, status, code);
    }

    [Fact]
    public async Task Extensions_are_written_as_top_level_members()
    {
        HttpResponseMessage response = await Client.GetAsync("/test/extensions", Ct);

        JsonElement error = await ErrorAssert.IsApiErrorAsync(response, HttpStatusCode.BadRequest, "test.import_failed");
        JsonElement importError = error.GetProperty("importErrors")[0];
        Assert.Equal(3, importError.GetProperty("row").GetInt32());
        Assert.Equal("import.missing_material", importError.GetProperty("code").GetString());
    }

    [Fact]
    public async Task A_reused_ApiError_instance_is_not_changed_and_each_response_has_its_own_traceId()
    {
        HttpResponseMessage first = await Client.GetAsync("/test/shared", Ct);
        HttpResponseMessage second = await Client.GetAsync("/test/shared", Ct);

        JsonElement firstError = await ErrorAssert.IsApiErrorAsync(first, HttpStatusCode.Conflict, "test.shared");
        JsonElement secondError = await ErrorAssert.IsApiErrorAsync(second, HttpStatusCode.Conflict, "test.shared");

        Assert.NotEqual(
            firstError.GetProperty("traceId").GetString(),
            secondError.GetProperty("traceId").GetString());
        Assert.Null(TestController.SharedError.TraceId);
        Assert.Null(TestController.SharedError.Type);
    }

    private const string ModelStateCode = "invalid";

    private static JsonElement FirstFieldError(JsonElement error)
    {
        return error.GetProperty("errors").EnumerateObject().First().Value[0];
    }

    private static async Task AssertNoSecretAsync(HttpResponseMessage response)
    {
        string body = await response.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("secret", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hunter2", body, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
///     Host with Newtonsoft defaults (PascalCase, nulls written, enums as numbers).
/// </summary>
public sealed class DefaultJsonErrorContractTests(DefaultJsonApp app)
    : ErrorContractTests(app), IClassFixture<DefaultJsonApp>;

/// <summary>
///     Host with the consumers' settings (camelCase, nulls ignored, enums as strings, indented).
/// </summary>
public sealed class ConsumerJsonErrorContractTests(ConsumerJsonApp app)
    : ErrorContractTests(app), IClassFixture<ConsumerJsonApp>;
