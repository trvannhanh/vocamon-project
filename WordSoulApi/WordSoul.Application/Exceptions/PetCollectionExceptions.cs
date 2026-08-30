namespace WordSoul.Application.Exceptions;

public sealed class PetCollectionRevisionException(string message) : WordSoulException(message)
{
    public override string Code => ErrorCodes.PetCollectionRevisionConflict;
}

public sealed class PetCollectionOrderException(string message) : WordSoulException(message)
{
    public override string Code => ErrorCodes.PetCollectionOrderInvalid;
}
