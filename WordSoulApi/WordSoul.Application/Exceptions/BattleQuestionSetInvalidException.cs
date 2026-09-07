namespace WordSoul.Application.Exceptions;

public sealed class BattleQuestionSetInvalidException : WordSoulException
{
    public override string Code => ErrorCodes.BattleQuestionSetInvalid;
    public IReadOnlyList<string> IssueCodes { get; }

    public BattleQuestionSetInvalidException(IEnumerable<string> issueCodes)
        : base("The battle question set is incomplete or violates its content contract.")
    {
        IssueCodes = issueCodes.Distinct(StringComparer.Ordinal).Order().ToList();
    }
}
