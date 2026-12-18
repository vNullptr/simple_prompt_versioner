namespace PromptVault.Api.Exceptions;

public class ModelUnavailableException : Exception
{
    public ModelUnavailableException(string message) : base(message)
    {
    }
}
