using System.Text.RegularExpressions;
using POS.Application.Common;

namespace POS.Application.Features.Music;

public sealed record MusicToolSettings(
    string ToolsPath,
    string OutputPath,
    int MaxFileSizeMb,
    int TimeoutSeconds,
    int MaxOutputBytes);

public sealed record ConvertedMusic(byte[] Bytes, string FileName, long SizeBytes);
public sealed record MusicConversionDto(byte[] Bytes, string FileName, long SizeBytes);

public interface IMusicConverter
{
    Task<Result<ConvertedMusic>> ConvertAsync(string canonicalYoutubeUrl, string outputFileName, CancellationToken ct = default, IProgress<int>? progress = null);
}

public sealed class ConvertYoutubeHandler(IMusicConverter converter)
{
    private static readonly string[] Hosts = { "youtube.com", "www.youtube.com", "m.youtube.com", "music.youtube.com", "youtu.be" };
    private static readonly Regex IdRegex = new("^[A-Za-z0-9_-]{11}$", RegexOptions.Compiled);

    public async Task<Result<MusicConversionDto>> HandleAsync(string? rawUrl, CancellationToken ct = default, IProgress<int>? progress = null)
    {
        var canonical = Normalize(rawUrl, out var id);
        if (canonical is null) return Result<MusicConversionDto>.Failure(new Error("invalid_url", "Link YouTube không hợp lệ."));
        var result = await converter.ConvertAsync(canonical, id + ".mp3", ct, progress).ConfigureAwait(false);
        if (!result.IsSuccess) return Result<MusicConversionDto>.Failure(result.Error!);
        var file = result.Value!;
        return Result<MusicConversionDto>.Success(new MusicConversionDto(file.Bytes, file.FileName, file.SizeBytes));
    }

    public static string? Normalize(string? rawUrl, out string id)
    {
        id = string.Empty;
        if (string.IsNullOrWhiteSpace(rawUrl)) return null;
        if (!Uri.TryCreate(rawUrl.Trim(), UriKind.Absolute, out var uri)) return null;
        if (uri.Scheme != Uri.UriSchemeHttps) return null;
        if (!string.IsNullOrEmpty(uri.UserInfo) || !uri.IsDefaultPort) return null;
        var host = uri.Host.ToLowerInvariant();
        if (!Hosts.Contains(host)) return null;
        if (uri.Query.Contains("list=", StringComparison.OrdinalIgnoreCase)) return null;
        string? candidate = null;
        if (host is "youtu.be")
        {
            candidate = uri.AbsolutePath.Trim('/');
        }
        else
        {
            var path = uri.AbsolutePath.TrimEnd('/');
            if (path.Equals("/watch", StringComparison.OrdinalIgnoreCase))
            {
                var match = Regex.Match(uri.Query, @"[?&]v=([^&]+)");
                if (match.Success) candidate = match.Groups[1].Value;
                if (uri.Query.Split('&').Count(p => p.StartsWith("v=", StringComparison.OrdinalIgnoreCase)) > 1) return null;
            }
            else if (path.StartsWith("/shorts/", StringComparison.OrdinalIgnoreCase)) candidate = path["/shorts/".Length..];
            else if (path.StartsWith("/embed/", StringComparison.OrdinalIgnoreCase)) candidate = path["/embed/".Length..];
        }
        if (candidate is null || !IdRegex.IsMatch(candidate)) return null;
        id = candidate;
        return "https://www.youtube.com/watch?v=" + candidate;
    }
}
