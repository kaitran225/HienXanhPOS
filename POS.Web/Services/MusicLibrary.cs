using Microsoft.AspNetCore.Hosting;
using POS.Application.Features.Music;
using POS.Web.Options;

namespace POS.Web.Services;

public sealed record MusicTrackDto(string Id, string Name, string Url, bool IsLocal, IReadOnlyList<int>? TagIds = null);

public sealed record MusicRenameResult(bool Ok, MusicTrackDto? Track, string? Error, int StatusCode);
public sealed record MusicDeleteResult(bool Ok, string? FileName, string? Error, int StatusCode);

public static class MusicLibrary
{
    private static readonly string[] Extensions = [".mp3", ".wav", ".m4a"];

    private static string OutputDirectory(IWebHostEnvironment env, MusicOptions options)
    {
        var configured = options.OutputPath;
        return Path.IsPathRooted(configured) ? configured : Path.Combine(env.ContentRootPath, configured);
    }

    private static string WebRoot(IWebHostEnvironment env) =>
        env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");

    private static string BuildUrl(string webRoot, string full)
    {
        if (full.StartsWith(Path.GetFullPath(webRoot) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            var rel = Path.GetRelativePath(webRoot, full).Replace(Path.DirectorySeparatorChar, '/');
            return "/" + Uri.EscapeDataString(rel).Replace("%2F", "/");
        }
        return "/music-files/" + Uri.EscapeDataString(Path.GetFileName(full));
    }

    public static IReadOnlyList<MusicTrackDto> List(IWebHostEnvironment env, MusicOptions options)
    {
        var output = OutputDirectory(env, options);
        var webRoot = WebRoot(env);
        var tracks = new List<MusicTrackDto>();
        if (!Directory.Exists(output)) return tracks;
        foreach (var file in Directory.GetFiles(output)
                     .Where(f => Extensions.Any(e => f.EndsWith(e, StringComparison.OrdinalIgnoreCase)))
                     .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            var full = Path.GetFullPath(file);
            tracks.Add(new MusicTrackDto(Path.GetFileName(full), Path.GetFileNameWithoutExtension(full), BuildUrl(webRoot, full), true));
        }
        return tracks;
    }

    public static MusicRenameResult Rename(IWebHostEnvironment env, MusicOptions options, string? fileName, string? newName)
    {
        var output = OutputDirectory(env, options);
        var webRoot = WebRoot(env);
        if (string.IsNullOrWhiteSpace(fileName) || !string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal))
            return new MusicRenameResult(false, null, "Không tìm thấy bài hát.", 404);
        var existing = List(env, options).FirstOrDefault(t => string.Equals(t.Id, fileName, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
            return new MusicRenameResult(false, null, "Không tìm thấy bài hát.", 404);
        var source = Path.GetFullPath(Path.Combine(output, existing.Id));
        var sourceRoot = Path.GetFullPath(output) + Path.DirectorySeparatorChar;
        if (!source.StartsWith(sourceRoot, StringComparison.OrdinalIgnoreCase) || !File.Exists(source))
            return new MusicRenameResult(false, null, "Không tìm thấy bài hát.", 404);
        var safe = MusicFileName.Sanitize(newName);
        if (safe.Length == 0)
            return new MusicRenameResult(false, null, "Tên bài không hợp lệ.", 400);
        var extension = Path.GetExtension(source);
        if (safe.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            safe = safe[..^extension.Length].Trim().TrimEnd('.', ' ');
        if (safe.Length == 0)
            return new MusicRenameResult(false, null, "Tên bài không hợp lệ.", 400);
        var target = Path.Combine(Path.GetFullPath(output), safe + extension);
        if (File.Exists(target) && !string.Equals(Path.GetFullPath(target), source, StringComparison.OrdinalIgnoreCase))
            return new MusicRenameResult(false, null, "Tên bài đã tồn tại.", 409);
        if (!string.Equals(Path.GetFullPath(target), source, StringComparison.Ordinal))
            File.Move(source, target);
        var track = new MusicTrackDto(Path.GetFileName(target), Path.GetFileNameWithoutExtension(target), BuildUrl(webRoot, target), true);
        return new MusicRenameResult(true, track, null, 200);
    }
    public static MusicDeleteResult Remove(IWebHostEnvironment env, MusicOptions options, string? fileName)
    {
        var output = OutputDirectory(env, options);
        if (string.IsNullOrWhiteSpace(fileName) || !string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal))
            return new MusicDeleteResult(false, null, "Không tìm thấy bài hát.", 404);
        var existing = List(env, options).FirstOrDefault(t => string.Equals(t.Id, fileName, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
            return new MusicDeleteResult(false, null, "Không tìm thấy bài hát.", 404);
        var full = Path.GetFullPath(Path.Combine(output, existing.Id));
        var root = Path.GetFullPath(output) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(full))
            return new MusicDeleteResult(false, null, "Không tìm thấy bài hát.", 404);
        try
        {
            File.Delete(full);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new MusicDeleteResult(false, null, "Không xoá được tệp nhạc. Kiểm tra quyền truy cập tệp.", 409);
        }
        return new MusicDeleteResult(true, existing.Id, null, 200);
    }
}
