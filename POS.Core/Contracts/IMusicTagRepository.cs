using POS.Core.Models;
namespace POS.Core.Contracts;
public interface IMusicTagRepository
{
    Task<IReadOnlyList<MusicTag>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<MusicTag?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<MusicTag?> FindByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<MusicTag> AddAsync(string name, CancellationToken cancellationToken = default);
    Task<bool> RenameAsync(int id, string name, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<string, IReadOnlyList<int>>> GetTrackTagsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<int>> GetTrackTagIdsAsync(string trackFile, CancellationToken cancellationToken = default);
    Task SetTrackTagsAsync(string trackFile, IReadOnlyCollection<int> tagIds, CancellationToken cancellationToken = default);
    Task RenameTrackAsync(string oldFile, string newFile, CancellationToken cancellationToken = default);
}
