namespace WordSoul.Application.Exceptions;

public sealed class PetEffectCompositionInvalidException : WordSoulException
{
    public override string Code => ErrorCodes.PetEffectCompositionInvalid;
    public IReadOnlyList<string> IssueCodes { get; }

    public PetEffectCompositionInvalidException(IEnumerable<string> issueCodes)
        : base(CreateMessage(issueCodes))
    {
        IssueCodes = issueCodes.Distinct(StringComparer.Ordinal).Order().ToList();
    }

    private static string CreateMessage(IEnumerable<string> issueCodes)
    {
        var codes = issueCodes.Distinct(StringComparer.Ordinal).Order().ToList();
        return codes.Count == 0
            ? "The pet effect composition is invalid."
            : $"The pet effect composition is invalid: {string.Join(", ", codes)}.";
    }
}
