namespace WordSoul.Application.Exceptions;

public sealed class PetRewardConfigurationException(string issueCode)
    : WordSoulException($"Pet reward configuration is invalid: {issueCode}.")
{
    public override string Code => ErrorCodes.PetRewardConfigurationInvalid;
    public string IssueCode { get; } = issueCode;
}
