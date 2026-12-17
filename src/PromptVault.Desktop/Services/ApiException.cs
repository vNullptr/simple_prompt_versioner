namespace PromptVault.Desktop.Services;

public class ApiException : Exception
{
    public ApiException(string message) : base(message)
    {
    }
}
