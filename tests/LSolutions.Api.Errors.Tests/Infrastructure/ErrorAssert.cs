using System.Net;
using System.Text.Json;

namespace LSolutions.Api.Errors.Tests.Infrastructure;

/// <summary>
///     Assertions for the ApiError contract.
/// </summary>
public static class ErrorAssert
{
    /// <summary>
    ///     Asserts the status, the problem+json media type, the RFC 9457 members, the code, a traceId and that no
    ///     member anywhere is null. Returns the parsed body.
    /// </summary>
    public static async Task<JsonElement> IsApiErrorAsync(HttpResponseMessage response, HttpStatusCode status,
        string code)
    {
        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.True(status == response.StatusCode, $"Expected {(int)status}, got {(int)response.StatusCode}: {body}");
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        JsonElement root = JsonDocument.Parse(body).RootElement;

        Assert.Equal(code, root.GetProperty("code").GetString());
        Assert.Equal((int)status, root.GetProperty("status").GetInt32());
        Assert.Equal($"{TestApp.TypeUriBase}{code}", root.GetProperty("type").GetString());
        Assert.False(string.IsNullOrEmpty(root.GetProperty("title").GetString()));
        Assert.False(string.IsNullOrEmpty(root.GetProperty("traceId").GetString()));
        AssertNoNulls(root, "$");

        return root;
    }

    private static void AssertNoNulls(JsonElement element, string path)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Null:
                Assert.Fail($"{path} is null");
                break;

            case JsonValueKind.Object:
                foreach (JsonProperty property in element.EnumerateObject())
                {
                    AssertNoNulls(property.Value, $"{path}.{property.Name}");
                }

                break;

            case JsonValueKind.Array:
                int index = 0;
                foreach (JsonElement item in element.EnumerateArray())
                {
                    AssertNoNulls(item, $"{path}[{index++}]");
                }

                break;
        }
    }
}
