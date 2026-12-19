using System.Collections.Concurrent;
using POS.Application.Features.Music;

namespace POS.Web.Services;

public sealed record MusicJobView(
    string Id,
    string Url,
    string Status,
    int Progress,
    string? FileName,
    string? Error,
    DateTime CreatedAt);

public sealed class MusicConversionJobStore(ConvertYoutubeHandler handler, ILogger<MusicConversionJobStore> logger)
{
    private sealed class Job
    {
        public string Id { get; init; } = string.Empty;
        public string Url { get; init; } = string.Empty;
        public string Status { get; set; } = "queued";
        public int Progress { get; set; }
        public string? FileName { get; set; }
        public string? Error { get; set; }
        public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
        public MusicJobView ToView() => new(Id, Url, Status, Progress, FileName, Error, CreatedAt);
    }

    private sealed class ActionProgress(Action<int> action) : IProgress<int>
    {
        public void Report(int value) => action(value);
    }

    private readonly ConcurrentDictionary<string, Job> _jobs = new();

    public IReadOnlyList<string> Enqueue(IReadOnlyList<string> urls, CancellationToken ct = default)
    {
        Prune();
        var jobs = new List<Job>();
        foreach (var url in urls)
        {
            var job = new Job { Id = Guid.NewGuid().ToString("N"), Url = url, Status = "queued", Progress = 0 };
            _jobs[job.Id] = job;
            jobs.Add(job);
        }
        _ = Task.Run(() => RunBatchAsync(jobs), CancellationToken.None);
        return jobs.Select(j => j.Id).ToList();
    }

    private async Task RunBatchAsync(List<Job> jobs)
    {
        foreach (var job in jobs)
        {
            try
            {
                job.Status = "running";
                job.Progress = 2;
                var progress = new ActionProgress(p => job.Progress = Math.Max(job.Progress, Math.Clamp(p, 0, 100)));
                var result = await handler.HandleAsync(job.Url, CancellationToken.None, progress).ConfigureAwait(false);
                if (!result.IsSuccess)
                {
                    job.Status = "error";
                    job.Error = result.Error?.Message ?? "Không thể chuyển video này.";
                    job.Progress = 0;
                    continue;
                }
                job.FileName = result.Value!.FileName;
                job.Progress = 100;
                job.Status = "done";
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Music conversion job failed {JobId}", job.Id);
                job.Status = "error";
                job.Error = "Không thể chuyển video này.";
                job.Progress = 0;
            }
        }
    }

    public MusicJobView? Get(string id) =>
        _jobs.TryGetValue(id, out var job) ? job.ToView() : null;

    public IReadOnlyList<MusicJobView> List()
    {
        Prune();
        return _jobs.Values.Where(j => j.Status is "queued" or "running" || (DateTime.UtcNow - j.CreatedAt) < TimeSpan.FromMinutes(30))
            .OrderBy(j => j.CreatedAt)
            .Select(j => j.ToView())
            .ToList();
    }

    private void Prune()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in _jobs)
        {
            if (entry.Value.Status is "done" or "error" && now - entry.Value.CreatedAt > TimeSpan.FromHours(1))
                _jobs.TryRemove(entry.Key, out _);
        }
    }
}
