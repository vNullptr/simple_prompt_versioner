using System.Text.RegularExpressions;

namespace PromptVault.Shared;

public static class TemplateRenderer
{
    private static readonly Regex VariablePattern = new(@"\{\{\s*([a-zA-Z_][a-zA-Z0-9_]*)\s*\}\}", RegexOptions.Compiled);

    public static IReadOnlyList<string> GetVariables(string template)
    {
        var names = new List<string>();
        foreach (Match match in VariablePattern.Matches(template))
        {
            var name = match.Groups[1].Value;
            if (!names.Contains(name))
            {
                names.Add(name);
            }
        }
        return names;
    }

    public static IReadOnlyList<string> GetMissingVariables(string template, IReadOnlyDictionary<string, string> values)
    {
        return GetVariables(template).Where(name => !values.ContainsKey(name)).ToList();
    }

    public static string Render(string template, IReadOnlyDictionary<string, string> values)
    {
        var missing = GetMissingVariables(template, values);
        if (missing.Count > 0)
        {
            throw new MissingVariablesException(missing);
        }
        return VariablePattern.Replace(template, match => values[match.Groups[1].Value]);
    }
}
