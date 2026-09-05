namespace WordSoul.Application.Exceptions;

public sealed class CombatRulesetUnavailableException()
    : WordSoulException("New matches are disabled because no verified combat ruleset is active.")
{
    public override string Code => ErrorCodes.CombatRulesetUnavailable;
}
