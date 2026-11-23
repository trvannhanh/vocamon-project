namespace WordSoul.Domain.Enums;

// Values are persisted in AnswerRecord. Never reorder or reuse them.
public enum AnswerOutcome
{
    Correct = 0,
    NearMiss = 1,       // Levenshtein distance ≤ threshold (typo, minor spelling)
    WrongWord = 2,      // Answered with another word from the same session
    Forgotten = 3,      // Completely wrong / unrelated answer
}
