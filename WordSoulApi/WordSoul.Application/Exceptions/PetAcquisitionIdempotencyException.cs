namespace WordSoul.Application.Exceptions;

public sealed class PetAcquisitionIdempotencyException(string message) : WordSoulException(message)
{
    public override string Code => ErrorCodes.PetAcquisitionIdempotencyConflict;
}
