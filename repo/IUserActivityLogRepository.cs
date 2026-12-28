using Microsoft.EntityFrameworkCore;
using Task_5.Models;
using Task5.Data;
using Task5.DTO;

namespace Task5.repo
{
    public interface IUserActivityLogRepository
    {
        Task AddAsync(UserActivityLog log, CancellationToken ct = default);
        Task<IReadOnlyList<ActivityLogItemDto>> GetByUserAsync(long userId, int take = 50, CancellationToken ct = default);
        Task<(IReadOnlyList<ActivityLogItemDto> Items, int TotalCount)> GetFilteredAsync(
            ActivityLogFilterDto filter, CancellationToken ct = default);
        Task<int> DeleteOlderThanAsync(DateTimeOffset cutoff, CancellationToken ct = default);
    }

    public sealed class UserActivityLogRepository(AppDbContext db) : IUserActivityLogRepository
    {
        public async Task AddAsync(UserActivityLog log, CancellationToken ct = default)
        {
            if (log.CreatedAt == default)
                log.CreatedAt = DateTimeOffset.UtcNow;
            if (log.OccurredAt == default)
                log.OccurredAt = log.CreatedAt;
            if (string.IsNullOrWhiteSpace(log.Action))
                log.Action = "Unknown";

            await db.UserActivityLogs.AddAsync(log, ct);
            await db.SaveChangesAsync(ct);
        }

        public async Task<IReadOnlyList<ActivityLogItemDto>> GetByUserAsync(
            long userId, int take = 50, CancellationToken ct = default) =>
            await db.UserActivityLogs
                .AsNoTracking()
                .Where(l => l.UserId == userId)
                .OrderByDescending(l => l.CreatedAt)
                .Take(Math.Clamp(take, 1, 500))
                .Select(l => new ActivityLogItemDto(
                    l.Id,
                    l.UserId,
                    l.User.Email,
                    l.Action,
                    l.CreatedAt,
                    l.IpAddress))
                .ToListAsync(ct);

        public async Task<(IReadOnlyList<ActivityLogItemDto> Items, int TotalCount)> GetFilteredAsync(
            ActivityLogFilterDto filter, CancellationToken ct = default)
        {
            var page = Math.Max(1, filter.Page);
            var pageSize = Math.Clamp(filter.PageSize, 1, 200);

            var query = db.UserActivityLogs.AsNoTracking();

            if (filter.UserId.HasValue)
                query = query.Where(l => l.UserId == filter.UserId.Value);
            if (!string.IsNullOrWhiteSpace(filter.Action))
                query = query.Where(l => l.Action == filter.Action);
            if (filter.From.HasValue)
                query = query.Where(l => l.CreatedAt >= filter.From.Value);
            if (filter.To.HasValue)
                query = query.Where(l => l.CreatedAt <= filter.To.Value);

            var total = await query.CountAsync(ct);

            var items = await query
                .OrderByDescending(l => l.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(l => new ActivityLogItemDto(
                    l.Id,
                    l.UserId,
                    l.User.Email,
                    l.Action,
                    l.CreatedAt,
                    l.IpAddress))
                .ToListAsync(ct);

            return (items, total);
        }

        public Task<int> DeleteOlderThanAsync(DateTimeOffset cutoff, CancellationToken ct = default) =>
            db.UserActivityLogs
                .Where(l => l.CreatedAt < cutoff)
                .ExecuteDeleteAsync(ct);
    }
}
