namespace WordSoul.Application.Exceptions;

public sealed class PetEvolutionIdempotencyException(string message) : WordSoulException(message)
{
    public override string Code => ErrorCodes.PetEvolutionIdempotencyConflict;
}

public sealed class PetEvolutionEligibilityException(string message) : WordSoulException(message)
{
    public override string Code => ErrorCodes.PetEvolutionNotEligible;
}
