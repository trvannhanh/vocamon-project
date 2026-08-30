namespace WordSoul.Application.Exceptions;

public sealed class PetActiveSelectionIdempotencyException(string message) : WordSoulException(message)
{
    public override string Code => ErrorCodes.PetActiveSelectionIdempotencyConflict;
}

public sealed class PetActiveSelectionStateException(string message) : WordSoulException(message)
{
    public override string Code => ErrorCodes.PetActiveSelectionStateInvalid;
}
