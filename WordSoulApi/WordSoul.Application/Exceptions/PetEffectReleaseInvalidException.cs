namespace WordSoul.Application.Exceptions;

public sealed class PetEffectReleaseInvalidException : WordSoulException
{
    public override string Code => ErrorCodes.PetEffectReleaseInvalid;
    public IReadOnlyList<string> IssueCodes { get; }

    public PetEffectReleaseInvalidException(IEnumerable<string> issueCodes)
        : base(CreateMessage(issueCodes))
    {
        IssueCodes = issueCodes.Distinct(StringComparer.Ordinal).Order().ToList();
    }

    private static string CreateMessage(IEnumerable<string> issueCodes)
    {
        var codes = issueCodes.Distinct(StringComparer.Ordinal).Order().ToList();
        return codes.Count == 0
            ? "The pet effect release violates scheduling or immutability rules."
            : $"The pet effect release is invalid: {string.Join(", ", codes)}.";
    }
}
