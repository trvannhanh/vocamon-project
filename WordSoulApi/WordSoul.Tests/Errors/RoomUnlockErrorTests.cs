using Microsoft.AspNetCore.Http;
using WordSoul.Api.Errors;
using WordSoul.Application.Exceptions;

namespace WordSoul.Tests.Errors;

public sealed class RoomUnlockErrorTests
{
    [Fact]
    public void LockedRoom_IsStableForbiddenContract()
    {
        var descriptor = ApiErrorCatalog.ForApplicationCode(ErrorCodes.RoomLocked);

        Assert.Equal(ErrorCodes.RoomLocked, descriptor.Code);
        Assert.Equal(StatusCodes.Status403Forbidden, descriptor.Status);
    }
}
