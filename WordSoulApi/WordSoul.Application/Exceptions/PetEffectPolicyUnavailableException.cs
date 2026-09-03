namespace WordSoul.Application.Exceptions;

public sealed class PetEffectPolicyUnavailableException(string reasonCode)
    : WordSoulException($"No pet effect policy release is currently available: {reasonCode}.")
{
    public override string Code => ErrorCodes.PetEffectPolicyUnavailable;
    public string ReasonCode { get; } = reasonCode;
}
