using System.Net;
using System.Text.RegularExpressions;

namespace POS.Web.Services;

/// <summary>Renders recipe steps (plain lines or markdown) into safe per-step HTML fragments.</summary>
public static partial class RecipeMarkdown
{
    public static IReadOnlyList<string> RenderSteps(string? markdown)
    {
        var steps = new List<string>();
        var lines = (markdown ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;
            line = HeadingPrefix().Replace(line, string.Empty);
            line = ListPrefix().Replace(line, string.Empty);
            if (line.Length == 0) continue;
            steps.Add(Inline(line));
        }
        return steps;
    }

    public static string Inline(string text)
    {
        var encoded = WebUtility.HtmlEncode(text);
        encoded = InlineCode().Replace(encoded, m => $"<code>{m.Groups[1].Value}</code>");
        encoded = Bold().Replace(encoded, "<strong>$1</strong>");
        encoded = Italic().Replace(encoded, "<em>$1</em>");
        encoded = Link().Replace(encoded, m =>
        {
            var rawUrl = m.Groups[2].Value;
            var decodedUrl = WebUtility.HtmlDecode(rawUrl);
            if (!decodedUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !decodedUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return m.Value;
            return $"<a href=\"{rawUrl}\" target=\"_blank\" rel=\"noopener\">{m.Groups[1].Value}</a>";
        });
        encoded = IngredientRef().Replace(encoded, m =>
        {
            var name = m.Groups[1].Value;
            var href = "/inventory?tab=monitor&amp;ingredient=" + Uri.EscapeDataString(WebUtility.HtmlDecode(name));
            return $"<a class=\"recipe-ing-ref\" href=\"{href}\" title=\"Xem trong kho nguyên liệu\">{name}</a>";
        });
        return encoded;
    }

    [GeneratedRegex("^#{1,6}\\s+")]
    private static partial Regex HeadingPrefix();

    [GeneratedRegex("^(?:[-*+]|\\d+[.)])\\s+")]
    private static partial Regex ListPrefix();

    [GeneratedRegex("`([^`]+)`")]
    private static partial Regex InlineCode();

    [GeneratedRegex(@"\*\*([^*]+)\*\*")]
    private static partial Regex Bold();

    [GeneratedRegex(@"(?<!\*)\*([^*]+)\*(?!\*)")]
    private static partial Regex Italic();

    [GeneratedRegex(@"\[([^\]]+)\]\(([^)\s]+)\)")]
    private static partial Regex Link();
    [GeneratedRegex(@"\[\[([^\[\]]+)\]\]")]
    private static partial Regex IngredientRef();
}
