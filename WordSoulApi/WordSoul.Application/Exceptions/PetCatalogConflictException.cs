namespace WordSoul.Application.Exceptions;

public sealed class PetCatalogConflictException : WordSoulException
{
    public override string Code => ErrorCodes.PetCatalogConflict;
    public IReadOnlyList<string> IssueCodes { get; }

    public PetCatalogConflictException(IEnumerable<string> issueCodes)
        : base(CreateMessage(issueCodes))
    {
        IssueCodes = issueCodes.Distinct(StringComparer.Ordinal).Order().ToList();
    }

    private static string CreateMessage(IEnumerable<string> issueCodes)
    {
        var codes = issueCodes.Distinct(StringComparer.Ordinal).Order().ToList();
        return codes.Count == 0
            ? "The pet catalog change conflicts with catalog integrity rules."
            : $"The pet catalog change conflicts with catalog integrity rules: {string.Join(", ", codes)}.";
    }
}
