namespace WordSoul.Application.Exceptions;

public sealed class PetExperienceIdempotencyException(string message) : WordSoulException(message)
{
    public override string Code => ErrorCodes.PetExperienceIdempotencyConflict;
}
