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
}
