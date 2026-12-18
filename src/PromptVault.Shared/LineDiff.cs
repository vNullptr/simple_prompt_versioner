namespace PromptVault.Shared;

public static class LineDiff
{
    public static IReadOnlyList<DiffLine> Compute(string? oldText, string? newText)
    {
        var oldLines = SplitLines(oldText);
        var newLines = SplitLines(newText);
        var common = new int[oldLines.Length + 1, newLines.Length + 1];

        for (var i = oldLines.Length - 1; i >= 0; i--)
        {
            for (var j = newLines.Length - 1; j >= 0; j--)
            {
                common[i, j] = oldLines[i] == newLines[j]
                    ? common[i + 1, j + 1] + 1
                    : Math.Max(common[i + 1, j], common[i, j + 1]);
            }
        }

        var result = new List<DiffLine>();
        int oldIndex = 0, newIndex = 0;
        while (oldIndex < oldLines.Length && newIndex < newLines.Length)
        {
            if (oldLines[oldIndex] == newLines[newIndex])
            {
                result.Add(new DiffLine(DiffKind.Unchanged, oldLines[oldIndex]));
                oldIndex++;
                newIndex++;
            }
            else if (common[oldIndex + 1, newIndex] >= common[oldIndex, newIndex + 1])
            {
                result.Add(new DiffLine(DiffKind.Removed, oldLines[oldIndex]));
                oldIndex++;
            }
            else
            {
                result.Add(new DiffLine(DiffKind.Added, newLines[newIndex]));
                newIndex++;
            }
        }
        for (; oldIndex < oldLines.Length; oldIndex++)
        {
            result.Add(new DiffLine(DiffKind.Removed, oldLines[oldIndex]));
        }
        for (; newIndex < newLines.Length; newIndex++)
        {
            result.Add(new DiffLine(DiffKind.Added, newLines[newIndex]));
        }
        return result;
    }

    private static string[] SplitLines(string? text)
    {
        return string.IsNullOrEmpty(text)
            ? Array.Empty<string>()
            : text.Replace("\r\n", "\n").Split('\n');
    }
}
