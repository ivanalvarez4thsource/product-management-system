namespace ProductManagement.Application.Exceptions;

public sealed class TokenGenerationException : Exception
{
    public TokenGenerationException()
        : base("Unable to generate an access token.")
    {
    }
}
