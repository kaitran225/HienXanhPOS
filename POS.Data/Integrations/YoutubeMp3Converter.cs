using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using POS.Application.Common;
using POS.Application.Features.Music;

namespace POS.Data.Integrations;

public sealed class YoutubeMp3Converter(MusicToolSettings settings) : IMusicConverter
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public async Task<Result<ConvertedMusic>> ConvertAsync(string canonicalYoutubeUrl, string outputFileName, CancellationToken ct = default, IProgress<int>? progress = null)
    {
        var ytDlp = Path.Combine(settings.ToolsPath, "yt-dlp.exe");
        var ffmpeg = Path.Combine(settings.ToolsPath, "ffmpeg.exe");
        if (!File.Exists(ytDlp) || !File.Exists(ffmpeg))
            return Result<ConvertedMusic>.Failure(new Error("converter_missing", "Không thể chuyển video này."));
        Directory.CreateDirectory(settings.OutputPath);
        await Gate.WaitAsync(ct).ConfigureAwait(false);
        var workDir = Path.Combine(settings.OutputPath, ".tmp-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(workDir);
            var outputTemplate = Path.Combine(workDir, "%(title).120B.%(ext)s");
            var args = new List<string>
            {
                "--no-config", "--no-playlist", "--no-warnings",
                "--socket-timeout", "15", "--retries", "1",
                "--no-exec",
                "--js-runtimes", "node",
                "-x", "--audio-format", "mp3",
                "--ffmpeg-location", ffmpeg,
                "-o", outputTemplate,
                canonicalYoutubeUrl
            };
            if (settings.MaxFileSizeMb > 0)
            {
                args.Insert(3, settings.MaxFileSizeMb + "M");
                args.Insert(3, "--max-filesize");
            }
            var output = string.Empty;
            var exitCode = -1;
            for (var attempt = 0; attempt < 2; attempt++)
            {
                if (attempt > 0)
                {
                    try { foreach (var old in Directory.GetFiles(workDir)) File.Delete(old); } catch { /* best effort */ }
                    await Task.Delay(1500, ct).ConfigureAwait(false);
                }
                using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                if (settings.TimeoutSeconds > 0) timeoutCts.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));
                (exitCode, output) = await RunAsync(ytDlp, args, timeoutCts.Token, attempt == 0 ? progress : null).ConfigureAwait(false);
                if (exitCode == 0) break;
            }
            if (exitCode != 0)
                return Result<ConvertedMusic>.Failure(new Error("conversion_failed", DescribeFailure(output)));
            var file = Directory.GetFiles(workDir, "*.mp3").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (file is null) return Result<ConvertedMusic>.Failure(new Error("conversion_failed", "Không thể chuyển video này."));
            var full = Path.GetFullPath(file);
            var root = Path.GetFullPath(workDir) + Path.DirectorySeparatorChar;
            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !full.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
                return Result<ConvertedMusic>.Failure(new Error("conversion_failed", "Không thể chuyển video này."));
            var info = new FileInfo(full);
            if (info.Length <= 0 || (settings.MaxFileSizeMb > 0 && info.Length > (long)settings.MaxFileSizeMb * 1024 * 1024))
                return Result<ConvertedMusic>.Failure(new Error("conversion_failed", "Tệp MP3 không hợp lệ."));
            var bytes = await File.ReadAllBytesAsync(full, ct).ConfigureAwait(false);
            var baseName = MusicFileName.Sanitize(Path.GetFileNameWithoutExtension(full));
            if (baseName.Length == 0) baseName = MusicFileName.Sanitize(Path.GetFileNameWithoutExtension(outputFileName));
            if (baseName.Length == 0) baseName = "youtube-" + Guid.NewGuid().ToString("N")[..8];
            var safeName = baseName + ".mp3";
            var target = Path.Combine(Path.GetFullPath(settings.OutputPath), safeName);
            var suffix = 1;
            while (File.Exists(target))
            {
                safeName = $"{baseName}-{suffix++}.mp3";
                target = Path.Combine(Path.GetFullPath(settings.OutputPath), safeName);
            }
            await File.WriteAllBytesAsync(target, bytes, ct).ConfigureAwait(false);
            progress?.Report(100);
            return Result<ConvertedMusic>.Success(new ConvertedMusic(bytes, safeName, bytes.Length));
        }
        catch (OperationCanceledException)
        {
            return Result<ConvertedMusic>.Failure(new Error("timeout", "Quá thời gian chuyển đổi."));
        }
        catch (Exception)
        {
            return Result<ConvertedMusic>.Failure(new Error("conversion_failed", "Không thể chuyển video này."));
        }
        finally
        {
            Gate.Release();
            try { if (Directory.Exists(workDir)) Directory.Delete(workDir, true); } catch { /* temp cleanup */ }
        }
    }

    private static string DescribeFailure(string output)
    {
        if (output.Contains("Sign in to confirm", StringComparison.OrdinalIgnoreCase) || output.Contains("not a bot", StringComparison.OrdinalIgnoreCase))
            return "YouTube yêu cầu xác minh. Thử lại sau ít phút.";
        if (output.Contains("403", StringComparison.Ordinal) || output.Contains("Forbidden", StringComparison.OrdinalIgnoreCase))
            return "YouTube tạm thời chặn tải video này. Thử lại sau ít phút.";
        if (output.Contains("Video unavailable", StringComparison.OrdinalIgnoreCase) || output.Contains("Private video", StringComparison.OrdinalIgnoreCase))
            return "Video không khả dụng hoặc ở chế độ riêng tư.";
        if (output.Contains("age", StringComparison.OrdinalIgnoreCase) && output.Contains("confirm", StringComparison.OrdinalIgnoreCase))
            return "Video giới hạn độ tuổi, cần đăng nhập để tải.";
        return "Không thể chuyển video này.";
    }

    private static readonly Regex DownloadPercent = new(@"\[download\]\s+([0-9]+(?:\.[0-9]+)?)%", RegexOptions.Compiled);

    private static async Task<(int ExitCode, string Output)> RunAsync(string fileName, IReadOnlyList<string> args, CancellationToken ct, IProgress<int>? progress = null)
    {
        var lastProgress = 0;
        void Report(int value)
        {
            if (value <= lastProgress) return;
            lastProgress = Math.Min(100, value);
            progress?.Report(lastProgress);
        }
        using var process = new Process();
        var psi = process.StartInfo;
        psi.FileName = fileName;
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;
        foreach (var arg in args) psi.ArgumentList.Add(arg);
        var captured = new StringBuilder();
        var sync = new object();
        void Append(string? line)
        {
            if (line is null) return;
            lock (sync)
            {
                if (captured.Length < 65536)
                {
                    captured.AppendLine(line.Length > 4096 ? line[..4096] : line);
                    if (captured.Length > 65536) captured.Length = 65536;
                }
                var percentMatch = DownloadPercent.Match(line);
                if (percentMatch.Success && double.TryParse(percentMatch.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var pct))
                    Report((int)Math.Round(Math.Clamp(pct, 0, 100) * 0.85));
                if (line.Contains("[ExtractAudio]", StringComparison.OrdinalIgnoreCase)) Report(90);
            }
        }
        process.OutputDataReceived += (_, e) => Append(e.Data);
        process.ErrorDataReceived += (_, e) => Append(e.Data);
        process.Start();
        progress?.Report(3);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        try
        {
            await process.WaitForExitAsync(ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { /* already exited */ }
            throw;
        }
        lock (sync) return (process.ExitCode, captured.ToString());
    }
}
