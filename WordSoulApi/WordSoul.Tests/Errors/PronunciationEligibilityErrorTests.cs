using FluentAssertions;
using Microsoft.AspNetCore.Http;
using WordSoul.Api.Errors;
using WordSoul.Application.Exceptions;

namespace WordSoul.Tests.Errors;

public sealed class PronunciationEligibilityErrorTests
{
    [Fact]
    public void Not_eligible_code_maps_to_unprocessable_entity()
    {
        var descriptor = ApiErrorCatalog.ForApplicationCode(ErrorCodes.PronunciationWordNotEligible);

        descriptor.Status.Should().Be(StatusCodes.Status422UnprocessableEntity);
        descriptor.Code.Should().Be("PRONUNCIATION_WORD_NOT_ELIGIBLE");
    }
}
