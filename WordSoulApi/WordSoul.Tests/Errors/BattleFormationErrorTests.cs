using Microsoft.AspNetCore.Http;
using WordSoul.Api.Errors;
using WordSoul.Application.Exceptions;

namespace WordSoul.Tests.Errors;

public sealed class BattleFormationErrorTests
{
    [Theory]
    [InlineData(ErrorCodes.FormationSlotCountInvalid)]
    [InlineData(ErrorCodes.DuplicatePetInFormation)]
    [InlineData(ErrorCodes.PetNotOwned)]
    [InlineData(ErrorCodes.PetNotEligible)]
    public void FormationFailure_HasStableHttp422Contract(string code)
    {
        var descriptor = ApiErrorCatalog.ForApplicationCode(code);

        Assert.Equal(code, descriptor.Code);
        Assert.Equal(StatusCodes.Status422UnprocessableEntity, descriptor.Status);
    }
}
