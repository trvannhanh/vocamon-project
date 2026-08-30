namespace WordSoul.Application.Exceptions;

public sealed class PetImageException(string code, string message) : WordSoulException(message)
{
    public override string Code { get; } = code;
}
