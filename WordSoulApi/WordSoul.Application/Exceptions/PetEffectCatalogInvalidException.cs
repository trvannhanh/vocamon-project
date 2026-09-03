namespace WordSoul.Application.Exceptions;

public sealed class PetEffectCatalogInvalidException : WordSoulException
{
    public override string Code => ErrorCodes.PetEffectCatalogInvalid;
    public IReadOnlyList<string> IssueCodes { get; }

    public PetEffectCatalogInvalidException(IEnumerable<string> issueCodes)
        : base(CreateMessage(issueCodes))
    {
        IssueCodes = issueCodes.Distinct(StringComparer.Ordinal).Order().ToList();
    }

    private static string CreateMessage(IEnumerable<string> issueCodes)
    {
        var codes = issueCodes.Distinct(StringComparer.Ordinal).Order().ToList();
        return codes.Count == 0
            ? "The pet effect catalog is invalid."
            : $"The pet effect catalog is invalid: {string.Join(", ", codes)}.";
    }
}
