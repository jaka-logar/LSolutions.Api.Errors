using FluentValidation;
using FluentValidation.Results;
using LSolutions.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LSolutions.Api.Errors.Tests.TestApi;

/// <summary>
///     Endpoints for every error path. <c>[Produces("application/json")]</c> mirrors the consumers' base
///     controllers: it must not turn error bodies into <c>application/json</c>.
/// </summary>
[ApiController]
[Route("test")]
[Produces("application/json")]
public sealed class TestController : ControllerBase
{
    public const string SecretText = "secret-host:5432 password=hunter2";

    /// <summary>
    ///     One instance returned by every request to <c>/test/shared</c>, the way a host might cache an error.
    /// </summary>
    public static readonly ApiError SharedError = ApiErrorFactory.Create(StatusCodes.Status409Conflict, "test.shared");

    [HttpPost("validate")]
    public IActionResult Validate(TestRequest request)
    {
        return Ok(request);
    }

    [HttpGet("not-found/{id:int}")]
    public IActionResult Missing(int id)
    {
        throw new NotFoundException(CommonErrorCodes.NotFound, new { Id = id });
    }

    [HttpGet("conflict")]
    public IActionResult ThrowConflict()
    {
        throw new ConflictException("test.name_taken", new { Name = "Sokol", Day = DayOfWeek.Monday, Note = (string?)null });
    }

    [HttpGet("upstream")]
    public IActionResult Upstream()
    {
        throw new UpstreamServiceException("test.upstream_failed", innerException: new HttpRequestException(SecretText));
    }

    [HttpGet("http-request")]
    public IActionResult UnhandledHttpRequest()
    {
        throw new HttpRequestException(SecretText);
    }

    [HttpGet("boom")]
    public IActionResult Boom()
    {
        throw new InvalidOperationException(SecretText);
    }

    [HttpGet("result-not-found")]
    public IActionResult ResultNotFound()
    {
        return NotFound();
    }

    [HttpGet("result-status/{status:int}")]
    public IActionResult ResultStatus(int status)
    {
        return StatusCode(status);
    }

    [HttpGet("protected")]
    [Authorize]
    public IActionResult Protected()
    {
        return Ok();
    }

    [HttpGet("admin")]
    [Authorize(Roles = "admin")]
    public IActionResult AdminOnly()
    {
        return Ok();
    }

    [HttpGet("redirect-login")]
    [Authorize(AuthenticationSchemes = RedirectAuthHandler.SchemeName)]
    public IActionResult RedirectLogin()
    {
        return Ok();
    }

    [HttpGet("extensions")]
    public IActionResult Extensions()
    {
        ApiError error = ApiErrorFactory.Create(StatusCodes.Status400BadRequest, "test.import_failed");
        error.Extensions = new Dictionary<string, object?>
        {
            ["importErrors"] = new[] { new { row = 3, code = "import.missing_material" } }
        };

        return new ApiErrorResult(error);
    }

    [HttpGet("shared")]
    public IActionResult Shared()
    {
        return new ApiErrorResult(SharedError);
    }
}

public sealed class TestRequest
{
    /// <summary>
    ///     Non-nullable on purpose: the implicit [Required] must not pre-empt FluentValidation.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    public string? Code { get; set; }

    public int Count { get; set; }
}

public sealed class TestRequestValidator : AbstractValidator<TestRequest>
{
    public TestRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty();
        RuleFor(x => x.Code).MaximumLength(5);

        // Rules on the whole request: their failures belong to no field.
        RuleFor(x => x).Must(x => x.Count >= 0);
        RuleFor(x => x).Custom((request, context) =>
        {
            if (request.Count == -2)
            {
                context.AddFailure(new ValidationFailure(null, "no property") { ErrorCode = "test.no_property" });
            }
        });
    }
}
