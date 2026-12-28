using Task_5.Models;
using Task5.DTO;

namespace Task5.repo
{
    public interface IUserRepository
    {
        Task<User?> GetByIdAsync(long id, CancellationToken ct = default);
        Task<User?> GetByEmailNormalizedAsync(string normalizedEmail, CancellationToken ct = default);

        Task<(IReadOnlyList<UserListItemDto> Items, int TotalCount)> GetPagedAsync(
            int page,
            int pageSize,
            string? search,
            CancellationToken ct = default);

        Task AddAsync(User user, CancellationToken ct = default);

        Task<int> SetStatusBulkAsync(
            IReadOnlyCollection<long> ids,
            string status,
            CancellationToken ct = default);

        Task<int> UnblockBulkAsync(
            IReadOnlyCollection<long> ids,
            CancellationToken ct = default);

        Task<int> DeleteBulkAsync(
            IReadOnlyCollection<long> ids,
            CancellationToken ct = default);

        Task<int> DeleteUnverifiedAsync(CancellationToken ct = default);

        Task UpdateLastActivityAsync(
            long id,
            DateTimeOffset timestamp,
            CancellationToken ct = default);
    }
}
