namespace WordSoul.Application.Policies;

public static class PetCombatAssetVerificationPolicy
{
    public const string ContractVersion = "M08-ASSET-VERIFICATION-CONTRACT-1.1";
    public static readonly TimeSpan VerificationLease = TimeSpan.FromSeconds(30);

    public const string NotOwned = "NOT_OWNED";
    public const string CatalogInactive = "CATALOG_INACTIVE";
    public const string Locked = "LOCKED";
    public const string TransferPending = "TRANSFER_PENDING";
    public const string Revoked = "REVOKED";
    public const string EligibilityExpired = "ELIGIBILITY_EXPIRED";
}
