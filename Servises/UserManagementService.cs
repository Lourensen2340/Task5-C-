using Task5.DTO;
using Task5.repo;
using Task_5.Models;

namespace Task5.Servises
{
    public sealed class UserManagementService(
        IUserRepository users,
        IUserActivityLogRepository activityLogs,
        TimeProvider timeProvider) : IUserManagementService
    {
        public Task<(IReadOnlyList<UserListItemDto> Items, int TotalCount)> GetPagedUsersAsync(
            int page,
            int pageSize,
            string? search,
            CancellationToken ct = default) =>
            users.GetPagedAsync(page, pageSize, search, ct);

        public async Task<int> BlockUsersAsync(
            IReadOnlyCollection<long> ids,
            long? actorId,
            CancellationToken ct = default)
        {
            var affected = await users.SetStatusBulkAsync(ids, "blocked", ct);
            await LogBulkActionAsync("BlockUsers", ids, actorId, ct);
            return affected;
        }

        public async Task<int> UnblockUsersAsync(
            IReadOnlyCollection<long> ids,
            long? actorId,
            CancellationToken ct = default)
        {
            var affected = await users.SetStatusBulkAsync(ids, "active", ct);
            await LogBulkActionAsync("UnblockUsers", ids, actorId, ct);
            return affected;
        }

        public async Task<int> DeleteUsersAsync(
            IReadOnlyCollection<long> ids,
            long? actorId,
            CancellationToken ct = default)
        {
            var affected = await users.DeleteBulkAsync(ids, ct);
            await LogBulkActionAsync("DeleteUsers", ids, actorId, ct);
            return affected;
        }

        public Task<int> DeleteUnverifiedAsync(
            long? actorId,
            CancellationToken ct = default) =>
            users.DeleteUnverifiedAsync(ct);

        private async Task LogBulkActionAsync(
            string action,
            IReadOnlyCollection<long> ids,
            long? actorId,
            CancellationToken ct)
        {
            if (ids.Count == 0)
                return;

            var now = timeProvider.GetUtcNow();
            foreach (var id in ids)
            {
                await activityLogs.AddAsync(new UserActivityLog
                {
                    UserId = id,
                    Action = action,
                    CreatedAt = now
                }, ct);
            }
        }
    }
}