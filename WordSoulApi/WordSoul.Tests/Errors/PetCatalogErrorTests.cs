using FluentAssertions;
using Microsoft.AspNetCore.Http;
using WordSoul.Api.Errors;
using WordSoul.Application.Exceptions;

namespace WordSoul.Tests.Errors;

public sealed class PetCatalogErrorTests
{
    [Fact]
    public void CatalogConflict_MapsToStableConflictResponse()
    {
        var descriptor = ApiErrorCatalog.ForApplicationCode(ErrorCodes.PetCatalogConflict);

        descriptor.Status.Should().Be(StatusCodes.Status409Conflict);
        descriptor.Code.Should().Be("PET_CATALOG_CONFLICT");
    }

    [Theory]
    [InlineData(ErrorCodes.PetImageInvalid, StatusCodes.Status422UnprocessableEntity)]
    [InlineData(ErrorCodes.PetImageRightsRequired, StatusCodes.Status422UnprocessableEntity)]
    [InlineData(ErrorCodes.PetImageUploadFailed, StatusCodes.Status502BadGateway)]
    [InlineData(ErrorCodes.PetRewardConfigurationInvalid, StatusCodes.Status422UnprocessableEntity)]
    [InlineData(ErrorCodes.PetAcquisitionIdempotencyConflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorCodes.PetExperienceIdempotencyConflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorCodes.PetEvolutionIdempotencyConflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorCodes.PetEvolutionNotEligible, StatusCodes.Status409Conflict)]
    public void PetImageErrors_MapToStableResponses(string code, int status)
    {
        var descriptor = ApiErrorCatalog.ForApplicationCode(code);

        descriptor.Code.Should().Be(code);
        descriptor.Status.Should().Be(status);
    }
}
