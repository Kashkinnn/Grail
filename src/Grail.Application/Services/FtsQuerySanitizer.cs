using System.Text.RegularExpressions;

namespace Grail.Application.Services;

public static partial class FtsQuerySanitizer
{
    private static readonly Regex SafeTokenRegex = MyRegex();

    public static string NormalizeAliases(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        // Normalize C# and C++ aliases before tokenizing so FTS5 finds exact matches
        var normalized = input
            .Replace("c#", "csharp", StringComparison.OrdinalIgnoreCase)
            .Replace("c++", "cpp", StringComparison.OrdinalIgnoreCase);

        return normalized;
    }

    public static string SanitizeForMatch(string? rawQuery)
    {
        if (string.IsNullOrWhiteSpace(rawQuery))
            return string.Empty;

        var trimmed = rawQuery.Trim();
        if (trimmed.Length > 200)
            trimmed = trimmed[..200];

        var aliased = NormalizeAliases(trimmed);

        var matches = SafeTokenRegex.Matches(aliased);
        if (matches.Count == 0)
            return string.Empty;

        var terms = new List<string>(matches.Count);
        foreach (Match m in matches)
        {
            var token = m.Value;
            // Filter out standalone FTS5 boolean keywords so they cannot cause syntax errors
            if (token.Equals("AND", StringComparison.OrdinalIgnoreCase) ||
                token.Equals("OR", StringComparison.OrdinalIgnoreCase) ||
                token.Equals("NOT", StringComparison.OrdinalIgnoreCase) ||
                token.Equals("NEAR", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // Quote each literal term and append prefix wildcard * for responsive type-ahead
            var escaped = token.Replace("\"", "\"\"");
            terms.Add($"\"{escaped}\"*");
        }

        return string.Join(" ", terms);
    }

    [GeneratedRegex(@"[A-Za-z0-9_+#\-]+", RegexOptions.Compiled)]
    private static partial Regex MyRegex();
}
