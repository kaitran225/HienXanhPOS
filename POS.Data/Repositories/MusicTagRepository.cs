using System.Data.Common;
using POS.Core.Contracts;
using POS.Core.Models;
namespace POS.Data.Repositories;
public sealed class MusicTagRepository : IMusicTagRepository
{
    private readonly IDbConnectionFactory _factory;
    public MusicTagRepository(IDbConnectionFactory factory) => _factory = factory;
    public async Task<IReadOnlyList<MusicTag>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = new List<MusicTag>();
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT id, name FROM music_tags ORDER BY name COLLATE NOCASE, id");
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            list.Add(new MusicTag { Id = reader.GetInt32(0), Name = reader.GetString(1) });
        return list;
    }
    public async Task<MusicTag?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT id, name FROM music_tags WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
            ? new MusicTag { Id = reader.GetInt32(0), Name = reader.GetString(1) }
            : null;
    }
    public async Task<MusicTag?> FindByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT id, name FROM music_tags WHERE name = @Name COLLATE NOCASE");
        cmd.Parameters.AddWithValue("@Name", name);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
            ? new MusicTag { Id = reader.GetInt32(0), Name = reader.GetString(1) }
            : null;
    }
    public async Task<MusicTag> AddAsync(string name, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("INSERT INTO music_tags (name) VALUES (@Name) RETURNING id");
        cmd.Parameters.AddWithValue("@Name", name);
        var id = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0);
        return new MusicTag { Id = id, Name = name };
    }
    public async Task<bool> RenameAsync(int id, string name, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("UPDATE music_tags SET name = @Name WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@Id", id);
        return await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0;
    }
    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var tx = await conn.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (var links = conn.CreateTextCommand("DELETE FROM music_track_tags WHERE tag_id = @Id"))
        {
            links.Transaction = tx;
            links.Parameters.AddWithValue("@Id", id);
            await links.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        await using var cmd = conn.CreateTextCommand("DELETE FROM music_tags WHERE id = @Id");
        cmd.Transaction = tx;
        cmd.Parameters.AddWithValue("@Id", id);
        var removed = await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0;
        await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
        return removed;
    }
    public async Task<IReadOnlyDictionary<string, IReadOnlyList<int>>> GetTrackTagsAsync(CancellationToken cancellationToken = default)
    {
        var map = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT track_file, tag_id FROM music_track_tags ORDER BY track_file, tag_id");
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var file = reader.GetString(0);
            if (!map.TryGetValue(file, out var list)) map[file] = list = new List<int>();
            list.Add(reader.GetInt32(1));
        }
        return map.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<int>)kv.Value, StringComparer.OrdinalIgnoreCase);
    }
    public async Task<IReadOnlyList<int>> GetTrackTagIdsAsync(string trackFile, CancellationToken cancellationToken = default)
    {
        var list = new List<int>();
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT tag_id FROM music_track_tags WHERE track_file = @File ORDER BY tag_id");
        cmd.Parameters.AddWithValue("@File", trackFile);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) list.Add(reader.GetInt32(0));
        return list;
    }
    public async Task SetTrackTagsAsync(string trackFile, IReadOnlyCollection<int> tagIds, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var tx = await conn.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (var clear = conn.CreateTextCommand("DELETE FROM music_track_tags WHERE track_file = @File"))
        {
            clear.Transaction = tx;
            clear.Parameters.AddWithValue("@File", trackFile);
            await clear.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        foreach (var tagId in tagIds.Distinct())
        {
            await using var insert = conn.CreateTextCommand(
                "INSERT OR IGNORE INTO music_track_tags (track_file, tag_id) SELECT @File, id FROM music_tags WHERE id = @TagId");
            insert.Transaction = tx;
            insert.Parameters.AddWithValue("@File", trackFile);
            insert.Parameters.AddWithValue("@TagId", tagId);
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
    public async Task RenameTrackAsync(string oldFile, string newFile, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var tx = await conn.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (var insert = conn.CreateTextCommand(
            "INSERT OR IGNORE INTO music_track_tags (track_file, tag_id) SELECT @NewFile, tag_id FROM music_track_tags WHERE track_file = @OldFile"))
        {
            insert.Transaction = tx;
            insert.Parameters.AddWithValue("@NewFile", newFile);
            insert.Parameters.AddWithValue("@OldFile", oldFile);
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        await using (var delete = conn.CreateTextCommand("DELETE FROM music_track_tags WHERE track_file = @OldFile"))
        {
            delete.Transaction = tx;
            delete.Parameters.AddWithValue("@OldFile", oldFile);
            await delete.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}
