using FluentAssertions;
using WordSoul.Api.Errors;
using WordSoul.Application.Exceptions;

namespace WordSoul.Tests.Errors;

public sealed class AiBudgetErrorTests
{
    [Fact]
    public void MonthlyBudgetExceeded_MapsToStable429ProblemDescriptor()
    {
        var exception = new AiMonthlyBudgetExceededException(
            new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc),
            500_000_000);

        var descriptor = ApiErrorCatalog.ForApplicationCode(exception.Code);

        descriptor.Code.Should().Be(ErrorCodes.AiMonthlyBudgetExceeded);
        descriptor.Status.Should().Be(429);
    }
}
