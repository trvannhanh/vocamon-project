using Microsoft.AspNetCore.Http;
using WordSoul.Api.Errors;
using WordSoul.Application.Exceptions;

namespace WordSoul.Tests.Errors;

public sealed class MatchLifecycleErrorTests
{
    [Fact]
    public void FinalizedMatchError_IsStableConflictContract()
    {
        var exception = new MatchAlreadyFinalizedException(42, "VICTORY");
        var descriptor = ApiErrorCatalog.ForApplicationCode(exception.Code);

        Assert.Equal(ErrorCodes.MatchAlreadyFinalized, exception.Code);
        Assert.Equal(StatusCodes.Status409Conflict, descriptor.Status);
        Assert.Equal(ErrorCodes.MatchAlreadyFinalized, descriptor.Code);
    }
}
