using Microsoft.AspNetCore.Http;
using WordSoul.Api.Errors;
using WordSoul.Application.Exceptions;

namespace WordSoul.Tests.Errors;

public sealed class BattleRetryErrorTests
{
    [Theory]
    [InlineData(ErrorCodes.ActiveMatchExists)]
    [InlineData(ErrorCodes.RoomCooldownActive)]
    public void RetryConflict_HasStableHttp409Contract(string code)
    {
        var descriptor = ApiErrorCatalog.ForApplicationCode(code);

        Assert.Equal(code, descriptor.Code);
        Assert.Equal(StatusCodes.Status409Conflict, descriptor.Status);
    }
}
