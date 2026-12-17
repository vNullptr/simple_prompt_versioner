namespace PromptVault.Shared;

public class MissingVariablesException : Exception
{
    public MissingVariablesException(IReadOnlyList<string> missing)
        : base($"Missing variables: {string.Join(", ", missing)}")
    {
        Missing = missing;
    }

    public IReadOnlyList<string> Missing { get; }
}
