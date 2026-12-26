using Microsoft.EntityFrameworkCore;
using Task_5.Models;
using Task5.Data;

namespace Task5.repo
{
    public interface IEmailConfirmationRepository
    {
        Task AddAsync(EmailConfirmation confirmation, CancellationToken ct = default);
        Task<EmailConfirmation?> GetByTokenHashAsync(string tokenHash, CancellationToken ct = default);
        Task<int> InvalidateActiveForUserAsync(long userId, CancellationToken ct = default);
        Task MarkConfirmedAsync(long confirmationId, DateTimeOffset confirmedAt, CancellationToken ct = default);
        Task<int> DeleteExpiredAsync(DateTimeOffset now, CancellationToken ct = default);
    }

    public sealed class EmailConfirmationRepository(AppDbContext db) : IEmailConfirmationRepository
    {
        public async Task AddAsync(EmailConfirmation confirmation, CancellationToken ct = default) =>
            await db.EmailConfirmations.AddAsync(confirmation, ct);

        public Task<EmailConfirmation?> GetByTokenHashAsync(string tokenHash, CancellationToken ct = default) =>
            db.EmailConfirmations
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.TokenHash == tokenHash, ct);

        public Task<int> InvalidateActiveForUserAsync(long userId, CancellationToken ct = default) =>
            db.EmailConfirmations
                .Where(c => c.UserId == userId && c.ConfirmedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.ExpiresAt, DateTimeOffset.UtcNow), ct);

        public Task MarkConfirmedAsync(long confirmationId, DateTimeOffset confirmedAt, CancellationToken ct = default) =>
            db.EmailConfirmations
                .Where(c => c.Id == confirmationId)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.ConfirmedAt, confirmedAt), ct);

        public Task<int> DeleteExpiredAsync(DateTimeOffset now, CancellationToken ct = default) =>
            db.EmailConfirmations
                .Where(c => c.ConfirmedAt == null && c.ExpiresAt < now)
                .ExecuteDeleteAsync(ct);
    }
}
