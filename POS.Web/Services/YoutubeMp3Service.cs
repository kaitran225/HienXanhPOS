using System.Diagnostics;
using System.Text;

namespace POS.Web.Services;

public sealed record YoutubeMp3Result(bool Success, string? FileName, byte[]? Bytes, string? Error);

public sealed class YoutubeMp3Service
{
    private static readonly SemaphoreSlim Gate = new(2, 2);
    private static readonly string[] SupportedHosts =
    {
        "www.youtube.com", "youtube.com", "m.youtube.com", "music.youtube.com", "youtu.be", "www.youtu.be"
    };
    private readonly string _ytDlpPath;
    private readonly string _ffmpegPath;

    public YoutubeMp3Service(IWebHostEnvironment env)
    {
        var tools = Path.Combine(env.ContentRootPath, "Tools");
        if (!File.Exists(Path.Combine(tools, "yt-dlp.exe")))
            tools = Path.Combine(AppContext.BaseDirectory, "Tools");
        _ytDlpPath = Path.Combine(tools, "yt-dlp.exe");
        _ffmpegPath = Path.Combine(tools, "ffmpeg.exe");
    }

    public static bool IsValidYoutubeUrl(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return false;
        if (!Uri.TryCreate(raw.Trim(), UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return false;
        var host = uri.Host.ToLowerInvariant();
        if (!SupportedHosts.Contains(host)) return false;
        var path = uri.AbsolutePath.ToLowerInvariant();
        if (host is "youtu.be" or "www.youtu.be") return path.Length > 1;
        if (path.StartsWith("/shorts/")) return true;
        if (path.StartsWith("/watch") && uri.Query.Contains("v=", StringComparison.OrdinalIgnoreCase)) return true;
        if (path.StartsWith("/live/")) return true;
        return false;
    }

    public async Task<YoutubeMp3Result> ConvertAsync(string url, CancellationToken ct)
    {
        if (!IsValidYoutubeUrl(url))
            return new YoutubeMp3Result(false, null, null, "Link YouTube không hợp lệ. Hỗ trợ link watch, shorts, live hoặc youtu.be.");
        if (!File.Exists(_ytDlpPath) || !File.Exists(_ffmpegPath))
            return new YoutubeMp3Result(false, null, null, "Thiếu yt-dlp.exe hoặc ffmpeg.exe trong thư mục Tools.");

        await Gate.WaitAsync(ct).ConfigureAwait(false);
        var workDir = Path.Combine(Path.GetTempPath(), "HienXanhPOS", "ytmp3", Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(workDir);
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromMinutes(3));
            var token = timeoutCts.Token;
            var outputTemplate = Path.Combine(workDir, "%(title)s.%(ext)s");
            var args = new List<string>
            {
                "-x", "--audio-format", "mp3", "--audio-quality", "0",
                "--no-progress", "--no-playlist",
                "--ffmpeg-location", _ffmpegPath,
                "-o", outputTemplate,
                url.Trim()
            };
            var (exitCode, output) = await RunAsync(_ytDlpPath, args, token).ConfigureAwait(false);
            if (exitCode != 0 && IsRateLimited(output))
            {
                await Task.Delay(TimeSpan.FromSeconds(3), token).ConfigureAwait(false);
                (exitCode, output) = await RunAsync(_ytDlpPath, args, token).ConfigureAwait(false);
            }
            if (exitCode != 0)
                return new YoutubeMp3Result(false, null, null, ExplainError(output, exitCode));

            var file = Directory.GetFiles(workDir, "*.mp3").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (file is null)
                return new YoutubeMp3Result(false, null, null, "Không tìm thấy tệp MP3 sau khi chuyển đổi.");
            var bytes = await File.ReadAllBytesAsync(file, token).ConfigureAwait(false);
            return new YoutubeMp3Result(true, Path.GetFileName(file), bytes, null);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new YoutubeMp3Result(false, null, null, "Quá thời gian chuyển đổi (3 phút).");
        }
        finally
        {
            Gate.Release();
            try { if (Directory.Exists(workDir)) Directory.Delete(workDir, true); } catch { /* temp cleanup */ }
        }
    }

    private static bool IsRateLimited(string output)
    {
        var text = output.ToLowerInvariant();
        return text.Contains("http error 429") || text.Contains("too many requests");
    }

    private static string ExplainError(string output, int exitCode)
    {
        if (string.IsNullOrWhiteSpace(output)) return $"yt-dlp lỗi (mã {exitCode}).";
        var lines = output.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        var errorLine = lines.LastOrDefault(l => l.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase));
        var raw = errorLine is null ? lines.LastOrDefault() ?? output.Trim() : errorLine["ERROR:".Length..].Trim();
        var text = (errorLine ?? output).ToLowerInvariant();
        if (text.Contains("sign in to confirm") || text.Contains("not a bot"))
            return "YouTube yêu cầu xác minh đăng nhập/bot. Thử cập nhật yt-dlp hoặc dùng link khác.";
        if (text.Contains("age") && (text.Contains("restricted") || text.Contains("confirm your age")))
            return "Video bị giới hạn độ tuổi.";
        if (text.Contains("private video"))
            return "Video ở chế độ riêng tư.";
        if (text.Contains("video unavailable"))
            return "Video không khả dụng.";
        if (text.Contains("unsupported url"))
            return "Link YouTube không được hỗ trợ.";
        if (text.Contains("http error 429") || text.Contains("too many requests"))
            return "YouTube đang giới hạn tần suất, thử lại sau ít phút.";
        return raw;
    }

    private static async Task<(int ExitCode, string Output)> RunAsync(string fileName, IEnumerable<string> args, CancellationToken ct)
    {
        using var process = new Process();
        var psi = process.StartInfo;
        psi.FileName = fileName;
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;
        psi.StandardOutputEncoding = Encoding.UTF8;
        psi.StandardErrorEncoding = Encoding.UTF8;
        foreach (var arg in args) psi.ArgumentList.Add(arg);

        var captured = new Queue<string>(200);
        void Capture(object _, DataReceivedEventArgs e)
        {
            if (e.Data is null) return;
            lock (captured)
            {
                if (captured.Count == 200) captured.Dequeue();
                captured.Enqueue(e.Data);
            }
        }
        process.OutputDataReceived += Capture;
        process.ErrorDataReceived += Capture;
        process.Start();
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
        string output;
        lock (captured) output = string.Join(Environment.NewLine, captured);
        return (process.ExitCode, output);
    }
}
