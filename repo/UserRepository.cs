using Microsoft.EntityFrameworkCore;
using Task5.Data;
using Task5.DTO;
using Task_5.Models;

namespace Task5.repo
{
    public sealed class UserRepository(AppDbContext db) : IUserRepository
    {
        public Task<User?> GetByIdAsync(long id, CancellationToken ct = default) =>
            db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

        public Task<User?> GetByEmailNormalizedAsync(string normalizedEmail, CancellationToken ct = default)
        {
            var normalized = normalizedEmail.Trim().ToLowerInvariant();
            return db.Users.FirstOrDefaultAsync(
                u => u.Email.ToLower() == normalized,
                ct);
        }

        public async Task<(IReadOnlyList<UserListItemDto> Items, int TotalCount)> GetPagedAsync(
            int page,
            int pageSize,
            string? search,
            CancellationToken ct = default)
        {
            var safePage = Math.Max(1, page);
            var safePageSize = Math.Clamp(pageSize, 1, 200);

            var query = db.Users.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(u =>
                    u.Name.ToLower().Contains(term) ||
                    u.Email.ToLower().Contains(term));
            }

            var totalCount = await query.CountAsync(ct);

            var items = await query
                .OrderBy(u => u.LastLoginAt == null)
                .ThenByDescending(u => u.LastLoginAt)
                .ThenByDescending(u => u.CreatedAt)
                .Skip((safePage - 1) * safePageSize)
                .Take(safePageSize)
                .Select(u => new UserListItemDto(
                    u.Id,
                    u.Name,
                    u.Email,
                    u.Status,
                    u.Status == "active" || u.EmailConfirmations.Any(c => c.UsedAt != null || c.ConfirmedAt != null),
                    u.CreatedAt,
                    u.LastLoginAt,
                    u.LastActivityAt))
                .ToListAsync(ct);

            return (items, totalCount);
        }

        public async Task AddAsync(User user, CancellationToken ct = default)
        {
            await db.Users.AddAsync(user, ct);
            await db.SaveChangesAsync(ct);
        }

        public Task<int> SetStatusBulkAsync(
            IReadOnlyCollection<long> ids,
            string status,
            CancellationToken ct = default)
        {
            if (ids.Count == 0)
                return Task.FromResult(0);

            return db.Users
                .Where(u => ids.Contains(u.Id))
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.Status, status), ct);
        }

        public async Task<int> UnblockBulkAsync(
            IReadOnlyCollection<long> ids,
            CancellationToken ct = default)
        {
            if (ids.Count == 0)
                return 0;

            var users = await db.Users
                .Where(u => ids.Contains(u.Id) && u.Status == "blocked")
                .ToListAsync(ct);

            foreach (var user in users)
            {
                var confirmed = await db.EmailConfirmations
                    .AnyAsync(c => c.UserId == user.Id && (c.UsedAt != null || c.ConfirmedAt != null), ct);
                user.Status = confirmed ? "active" : "unverified";
            }

            await db.SaveChangesAsync(ct);
            return users.Count;
        }

        public Task<int> DeleteBulkAsync(
            IReadOnlyCollection<long> ids,
            CancellationToken ct = default)
        {
            if (ids.Count == 0)
                return Task.FromResult(0);

            return db.Users
                .Where(u => ids.Contains(u.Id))
                .ExecuteDeleteAsync(ct);
        }

        public Task<int> DeleteUnverifiedAsync(CancellationToken ct = default) =>
            db.Users
                .Where(u => u.Status == "unverified")
                .ExecuteDeleteAsync(ct);

        public Task UpdateLastActivityAsync(
            long id,
            DateTimeOffset timestamp,
            CancellationToken ct = default) =>
            db.Users
                .Where(u => u.Id == id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(u => u.LastActivityAt, timestamp)
                    .SetProperty(u => u.LastSeenAt, timestamp), ct);
    }
}
