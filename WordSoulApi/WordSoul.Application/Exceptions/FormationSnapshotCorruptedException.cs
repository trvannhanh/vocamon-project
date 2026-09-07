namespace WordSoul.Application.Exceptions;

public sealed class FormationSnapshotCorruptedException : WordSoulException
{
    public override string Code => ErrorCodes.FormationSnapshotCorrupted;

    public FormationSnapshotCorruptedException()
        : base("The battle formation snapshot is missing, corrupted or inconsistent with combat state.") { }

    public FormationSnapshotCorruptedException(Exception innerException)
        : base("The battle formation snapshot is missing, corrupted or inconsistent with combat state.", innerException) { }
}
