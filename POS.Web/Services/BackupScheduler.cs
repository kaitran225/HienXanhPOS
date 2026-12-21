namespace POS.Web.Services;
/// <summary>Writes a JSON catalogue backup daily under data/backups and keeps the latest 14 files.</summary>
public sealed class BackupScheduler(SettingsBackupService backup, IHostEnvironment env, ILogger<BackupScheduler> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken).ConfigureAwait(false); }
        catch (OperationCanceledException) { return; }
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var dir = Path.Combine(env.ContentRootPath, "data", "backups");
                Directory.CreateDirectory(dir);
                var json = await backup.ExportAsync(stoppingToken).ConfigureAwait(false);
                var file = Path.Combine(dir, $"hienxanh-backup-{DateTime.Now:yyyyMMdd-HHmmss}.json");
                await File.WriteAllTextAsync(file, json, stoppingToken).ConfigureAwait(false);
                foreach (var old in Directory.EnumerateFiles(dir, "hienxanh-backup-*.json").OrderByDescending(f => f).Skip(14))
                {
                    try { File.Delete(old); } catch { /* best effort */ }
                }
                logger.LogInformation("Scheduled backup saved to {File}", file);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex) { logger.LogWarning(ex, "Scheduled backup failed"); }
            try { await Task.Delay(TimeSpan.FromHours(24), stoppingToken).ConfigureAwait(false); }
            catch (OperationCanceledException) { break; }
        }
    }
}
