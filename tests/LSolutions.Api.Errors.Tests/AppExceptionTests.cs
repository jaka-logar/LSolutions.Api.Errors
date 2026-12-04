using LSolutions.Errors;

namespace LSolutions.Api.Errors.Tests;

public sealed class AppExceptionTests
{
    [Fact]
    public void Message_is_the_code_so_no_free_text_can_reach_the_client()
    {
        NotFoundException exception = new("area.reason");

        Assert.Equal("area.reason", exception.Message);
        Assert.Null(exception.Args);
    }

    [Fact]
    public void Each_type_carries_its_status()
    {
        Assert.Equal(400, new BadRequestException("c").StatusCode);
        Assert.Equal(403, new ForbiddenAppException("c").StatusCode);
        Assert.Equal(404, new NotFoundException("c").StatusCode);
        Assert.Equal(409, new ConflictException("c").StatusCode);
        Assert.Equal(502, new UpstreamServiceException("c").StatusCode);
    }

    [Fact]
    public void Anonymous_object_args_are_camelCased_with_enum_names_and_without_nulls()
    {
        ConflictException exception = new("c", new { RegistrationId = 7, Day = DayOfWeek.Friday, Note = (string?)null });

        Assert.Equal(2, exception.Args!.Count);
        Assert.Equal(7, exception.Args["registrationId"]);
        Assert.Equal("Friday", exception.Args["day"]);
    }

    [Fact]
    public void Dictionary_args_are_normalized_too()
    {
        Dictionary<string, object?> args = new() { ["MemberId"] = 3, ["Skip"] = null };
        Dictionary<string, int> typed = new() { ["Count"] = 2 };

        Assert.Equal(3, new BadRequestException("c", args).Args!["memberId"]);
        Assert.False(new BadRequestException("c", args).Args!.ContainsKey("skip"));
        Assert.Equal(2, new BadRequestException("c", typed).Args!["count"]);
    }

    [Fact]
    public void Empty_args_become_null()
    {
        Assert.Null(new NotFoundException("c", new { }).Args);
        Assert.Null(new NotFoundException("c", new { Id = (int?)null }).Args);
    }

    [Fact]
    public void A_blank_code_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => new NotFoundException(" "));
    }

    [Fact]
    public void Status_without_a_body_maps_to_a_common_code()
    {
        Assert.Equal(CommonErrorCodes.NotFound, ApiErrorFactory.CodeForStatus(404));
        Assert.Equal(CommonErrorCodes.MethodNotAllowed, ApiErrorFactory.CodeForStatus(405));
        Assert.Equal(CommonErrorCodes.UnsupportedMediaType, ApiErrorFactory.CodeForStatus(415));
        Assert.Equal(CommonErrorCodes.BadRequest, ApiErrorFactory.CodeForStatus(422));
        Assert.Equal(CommonErrorCodes.TooManyRequests, ApiErrorFactory.CodeForStatus(429));
        Assert.Equal(CommonErrorCodes.Unexpected, ApiErrorFactory.CodeForStatus(501));
        Assert.Equal(CommonErrorCodes.UpstreamUnavailable, ApiErrorFactory.CodeForStatus(502));
        Assert.Equal(CommonErrorCodes.ServiceUnavailable, ApiErrorFactory.CodeForStatus(503));
    }
}
