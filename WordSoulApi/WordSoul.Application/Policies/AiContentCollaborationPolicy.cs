namespace WordSoul.Application.Policies;

public static class AiContentCollaborationPolicy
{
    public const string Version = "M02-AI-CONTENT-COLLABORATION-1.0";
    public const int LeaseMinutes = 15;
    public const string RedisUnavailableWarning = "AI_CONTENT_COLLABORATION_DEGRADED";
    public const string LeaseRequiredCode = "AI_EDIT_LEASE_REQUIRED";
    public const string LeaseInvalidCode = "AI_EDIT_LEASE_INVALID";
    public const string LeaseHeldCode = "AI_EDIT_LEASE_HELD_BY_ANOTHER_EDITOR";
}
