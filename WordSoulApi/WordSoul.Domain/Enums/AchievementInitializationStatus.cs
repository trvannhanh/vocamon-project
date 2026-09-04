namespace WordSoul.Domain.Enums;

public enum AchievementInitializationStatus
{
    NewUserBaseline = 0,
    ExistingStatePreserved = 1,
    RetrospectiveEligible = 2,
    RetrospectiveNotEligible = 3,
    RetrospectiveIndeterminate = 4
}
