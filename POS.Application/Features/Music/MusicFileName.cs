using System.Text;

namespace POS.Application.Features.Music;

public static class MusicFileName
{
    public static string Sanitize(string? value, int maxLength = 120)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var sb = new StringBuilder();
        var lastSpace = false;
        foreach (var raw in value.Normalize(NormalizationForm.FormC))
        {
            if (char.IsControl(raw) || raw is 'ㅤ' or 'ᅟ' or 'ᅠ' or 'ﾠ' or '​' or '‌' or '‍' or '⁠' or '﻿') continue;
            if (char.IsWhiteSpace(raw) || raw is '/' or '\\' or ':' or '*' or '?' or '"' or '<' or '>' or '|')
            {
                if (!lastSpace && sb.Length > 0) { sb.Append(' '); lastSpace = true; }
                continue;
            }
            sb.Append(raw);
            lastSpace = false;
        }
        var result = sb.ToString().Trim().TrimEnd('.', ' ');
        if (result.Length > maxLength) result = result[..maxLength].Trim().TrimEnd('.', ' ');
        if (result.Length == 0) return string.Empty;
        var stem = result.Split('.')[0].ToUpperInvariant();
        if (stem is "CON" or "PRN" or "AUX" or "NUL" ||
            (stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)) && char.IsDigit(stem[3])))
            result = "_" + result;
        return result;
    }
}
