using Task5.DTO;

namespace Task5.Servises
{
        public interface IUserManagementService
        {
            Task<(IReadOnlyList<UserListItemDto> Items, int TotalCount)> GetPagedUsersAsync(
                int page, int pageSize, string? search, CancellationToken ct = default);
            Task<int> BlockUsersAsync(IReadOnlyCollection<long> ids, long? actorId, CancellationToken ct = default);
            Task<int> UnblockUsersAsync(IReadOnlyCollection<long> ids, long? actorId, CancellationToken ct = default);
            Task<int> DeleteUsersAsync(IReadOnlyCollection<long> ids, long? actorId, CancellationToken ct = default);
            Task<int> DeleteUnverifiedAsync(long? actorId, CancellationToken ct = default);
        }
    
}
