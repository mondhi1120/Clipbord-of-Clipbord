using System.Text.RegularExpressions;
using ClipboardOrganizer.Models;

namespace ClipboardOrganizer.Services;

public enum CoordinateSeparator
{
    None,
    Space,
    NewLine
}

public sealed record NamedRow(string Name, string Content);

public sealed record OutputPreview(string Content, IReadOnlyList<NamedRow> Rows);

public static partial class OutputFormatter
{
    public static OutputPreview CreatePreview(
        IReadOnlyList<ClipboardEntry> entries,
        string namesInput,
        bool minecraftMode,
        bool useBrackets,
        CoordinateSeparator separator)
    {
        string[] names = namesInput.Length == 0
            ? []
            : namesInput.ReplaceLineEndings("\n").Split('\n');
        var rows = new NamedRow[Math.Max(names.Length, entries.Count)];
        var contentItems = new List<string>(entries.Count);

        for (var index = 0; index < rows.Length; index++)
        {
            string name = index < names.Length ? names[index] : string.Empty;
            string content = string.Empty;

            if (index < entries.Count)
            {
                content = entries[index].OriginalText;
                if (!minecraftMode)
                {
                    contentItems.Add(content);
                }
                else if (NormalizeCoordinate(content) is { } coordinate)
                {
                    content = $"[{coordinate}]";
                    contentItems.Add(useBrackets ? content : coordinate);
                }
            }

            rows[index] = new NamedRow(name, content);
        }

        string delimiter = minecraftMode ? GetCoordinateSeparator(separator) : Environment.NewLine;
        return new OutputPreview(string.Join(delimiter, contentItems), rows);
    }

    public static string FormatTable(IReadOnlyList<NamedRow> rows) =>
        string.Join(Environment.NewLine, rows.Select(row =>
            $"{row.Name}: {row.Content.ReplaceLineEndings("\\n")}"));

    private static string? NormalizeCoordinate(string text)
    {
        text = text.Trim();
        if (text.Contains('\r') || text.Contains('\n'))
        {
            return null;
        }

        string[] parts = text.Contains(',')
            ? text.Split(',', StringSplitOptions.TrimEntries)
            : text.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);

        return parts.Length == 3 && parts.All(SignedInteger().IsMatch)
            ? string.Join(',', parts)
            : null;
    }

    private static string GetCoordinateSeparator(CoordinateSeparator separator) => separator switch
    {
        CoordinateSeparator.Space => " ",
        CoordinateSeparator.NewLine => Environment.NewLine,
        _ => string.Empty
    };

    [GeneratedRegex(@"\A[+-]?[0-9]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex SignedInteger();
}
