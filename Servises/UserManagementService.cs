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
            await LogActorActionAsync("BlockUsers", actorId, ids, ct);
            return affected;
        }

        public async Task<int> UnblockUsersAsync(
            IReadOnlyCollection<long> ids,
            long? actorId,
            CancellationToken ct = default)
        {
            var affected = await users.UnblockBulkAsync(ids, ct);
            await LogActorActionAsync("UnblockUsers", actorId, ids, ct);
            return affected;
        }

        public async Task<int> DeleteUsersAsync(
            IReadOnlyCollection<long> ids,
            long? actorId,
            CancellationToken ct = default)
        {
            await LogActorActionAsync("DeleteUsers", actorId, ids, ct);
            return await users.DeleteBulkAsync(ids, ct);
        }

        public async Task<int> DeleteUnverifiedAsync(
            long? actorId,
            CancellationToken ct = default)
        {
            await LogActorActionAsync("DeleteUnverified", actorId, Array.Empty<long>(), ct);
            return await users.DeleteUnverifiedAsync(ct);
        }

        private async Task LogActorActionAsync(
            string action,
            long? actorId,
            IReadOnlyCollection<long> ids,
            CancellationToken ct)
        {
            if (!actorId.HasValue)
                return;

            var now = timeProvider.GetUtcNow();
            var suffix = ids.Count == 0 ? string.Empty : $":{string.Join(',', ids)}";
            await activityLogs.AddAsync(new UserActivityLog
            {
                UserId = actorId.Value,
                Action = action + suffix,
                CreatedAt = now,
                OccurredAt = now
            }, ct);
        }
    }
}
