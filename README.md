# LSolutions.Api.Errors

One error format for ASP.NET Core APIs. Every failure returns the same
[RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) `application/problem+json` body with a stable `code`
the client translates. This covers:

- thrown exceptions;
- 401 and 403 responses;
- FluentValidation failures;
- model-binding failures;
- unknown routes, 405 and 415.

| Package | What it contains |
| --- | --- |
| `LSolutions.Errors` | The exceptions to throw and the common error codes. It has no dependencies, so domain and service layers can use it too. |
| `LSolutions.Api.Errors` | The ASP.NET Core side: the error body, its writer, the handlers and the validation filter. |

## Setup

```csharp
builder.Services
    .AddControllers()
    .AddNewtonsoftJson(/* your settings */);           // required: error bodies use the same settings

builder.Services.AddValidatorsFromAssemblyContaining<Program>();  // FluentValidation validators
builder.Services.AddApiErrors(o => o.TypeUriBase = "https://myapi/errors/");

var app = builder.Build();

app.UseApiErrors();        // first, before routing, authentication and authorization
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
```

**`AddApiErrors` registers:**
- the exception handler;
- the 401/403 body;
- the FluentValidation filter, which runs the validator of every action argument;
- the model-binding error factory.

**It also changes two MVC defaults:**
- It turns off the implicit `[Required]` on non-nullable reference types, so FluentValidation is the only validation and its codes reach the client.
- It turns off MVC's own `ProblemDetails` for client errors, so those responses get the same body as everything else.

## Throwing errors

Throw instead of building error responses:

```csharp
throw new NotFoundException(CommonErrorCodes.NotFound, new { id });
throw new ConflictException("association.name_taken", new { name = request.Name });
throw new UpstreamServiceException("payments.unavailable", innerException: ex);
```

| Exception | Status |
| --- | --- |
| `BadRequestException` | 400 |
| `ForbiddenAppException` | 403 |
| `NotFoundException` | 404 |
| `ConflictException` | 409 |
| `UpstreamServiceException` | 502 |
| Your own subclass of `AppException` | any |

**Exceptions carry a code and args, never text for the client:**
- The exception message is the code. Inner exceptions and stack traces go to the log only.
- Args can be an anonymous object or a dictionary. Their keys are camel-cased, enum values become their names, and null values are dropped.

**Unhandled exceptions are mapped too:**

| Exception | Response |
| --- | --- |
| `HttpRequestException` | 502 `common.upstream_unavailable` |
| Kestrel's `BadHttpRequestException` | its own status, e.g. 413 `common.payload_too_large` |
| Anything else | 500 `common.unexpected` |
| A request the client aborted | logged; no body is written |

To return an error from an action or filter instead of throwing, use `new ApiErrorResult(ApiErrorFactory.Create(...))`. Never use an `ObjectResult`: a `[Produces("application/json")]` attribute would rewrite its content type.

## The contract

```json
{
  "type": "https://myapi/errors/common.validation_failed",
  "title": "Bad Request",
  "status": 400,
  "code": "common.validation_failed",
  "errors": {
    "name": [ { "code": "NotEmptyValidator" } ],
    "code": [ { "code": "MaximumLengthValidator", "args": { "maxLength": 5, "totalLength": 8 } } ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
}
```

| Member | Meaning |
| --- | --- |
| `type` | `TypeUriBase` + `code`, or `about:blank` when no base is set. |
| `title` | The HTTP reason phrase. Not translated, and not for display. |
| `status` | The HTTP status code. |
| `code` | A stable `area.reason` code the client translates. It is the only source of displayed text. |
| `args` | Interpolation values for the translated message. |
| `errors` | Per-field errors, keyed by the camel-cased field path. A failure that belongs to no field (a malformed or missing body, a rule on the whole request) is under `request`. A field error's `code` is the FluentValidation error code, or `invalid` for a value that couldn't be read. Its `args` are the validator's placeholder values. |
| `traceId` | The W3C trace id of the request, for finding it in the logs. |

**The shape is fixed by the package,** whatever the host's JSON settings:
- member names are fixed;
- absent members are left out, never written as `null`.

**Extension members:** a project can add top-level members through `ApiError.Extensions`, for example `importErrors`. Their keys are written as given, so use camelCase.

### Common codes (`CommonErrorCodes`)

| Code | Status |
| --- | --- |
| `common.bad_request` | 400, and any other bodiless 4xx |
| `common.validation_failed` | 400 |
| `common.unauthorized` | 401 |
| `common.forbidden` | 403 |
| `common.not_found` | 404, including unknown routes |
| `common.method_not_allowed` | 405 |
| `common.payload_too_large` | 413 |
| `common.unsupported_media_type` | 415 |
| `common.too_many_requests` | 429 |
| `common.unexpected` | 500, and any other bodiless 5xx |
| `common.upstream_unavailable` | 502 |
| `common.service_unavailable` | 503 |

## Development

```bash
dotnet build LSolutions.Api.Errors.slnx
dotnet test  LSolutions.Api.Errors.slnx
```

The tests run every error path against an in-memory host twice: once with Newtonsoft's default settings and once with camelCase, ignored nulls and string enums.

## Releasing

1. Raise `<Version>` in `Directory.Build.props`. Both packages share one version.
2. Commit and push `master`.
3. Tag the commit with `v<version>` and push the tag.

The tag starts `.github/workflows/publish.yml`, which runs the tests, packs both packages and pushes them to nuget.org. It stops if the tag and `<Version>` differ.

Publishing uses nuget.org [Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing), so no API key is stored. It needs a Trusted Publishing policy on nuget.org for this repository and `publish.yml`, and a repository secret `NUGET_USER` with the nuget.org user name.

Published versions can be unlisted on nuget.org, but never deleted.

## License

MIT
