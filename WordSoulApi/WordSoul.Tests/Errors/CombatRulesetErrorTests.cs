using Microsoft.AspNetCore.Http;
using WordSoul.Api.Errors;
using WordSoul.Application.Exceptions;

namespace WordSoul.Tests.Errors;

public sealed class CombatRulesetErrorTests
{
    [Fact]
    public void MissingActiveRuleset_IsStableServiceUnavailableContract()
    {
        var error = new CombatRulesetUnavailableException();
        var descriptor = ApiErrorCatalog.ForApplicationCode(error.Code);

        Assert.Equal(ErrorCodes.CombatRulesetUnavailable, descriptor.Code);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, descriptor.Status);
    }
}
