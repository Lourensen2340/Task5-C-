using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Task5.Data;
using Task5.DTO;
using Task5.repo;
using Task_5.Models;

namespace Task5.Servises;

public sealed class PasswordResetService(
    AppDbContext db,
    IUserRepository users,
    IUserActivityLogRepository activityLogs,
    IEmailSender emailSender,
    IPasswordHasher<User> passwordHasher,
    TimeProvider timeProvider) : IPasswordResetService
{
    public async Task RequestPasswordResetAsync(
        ForgotPasswordDto dto,
        string resetUrlTemplate,
        CancellationToken ct = default)
    {
        var normalized = dto.Email.Trim().ToLowerInvariant();
        var user = await users.GetByEmailNormalizedAsync(normalized, ct);
        if (user is null)
            return;

        if (string.Equals(user.Status, "blocked", StringComparison.OrdinalIgnoreCase))
            return;

        var now = timeProvider.GetUtcNow();

        await db.PasswordResetTokens
            .Where(t => t.UserId == user.Id && t.UsedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, now), ct);

        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
        var tokenHash = Sha256Hex(rawToken);

        db.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = user.Id,
            TokenHash = tokenHash,
            ExpiresAt = now.AddMinutes(30),
            CreatedAt = now
        });
        await db.SaveChangesAsync(ct);

        var resetLink = resetUrlTemplate
            .Replace("{email}", Uri.EscapeDataString(user.Email))
            .Replace("{token}", Uri.EscapeDataString(rawToken));

        var body = $"""
            <p>Вы запросили восстановление пароля для <b>{System.Net.WebUtility.HtmlEncode(user.Email)}</b>.</p>
            <p><a href="{resetLink}">Сбросить пароль</a></p>
            <p>Ссылка действует 30 минут. Если это были не вы, просто проигнорируйте письмо.</p>
            """;

        await emailSender.SendAsync(user.Email, "Восстановление пароля", body, ct);

        await activityLogs.AddAsync(new UserActivityLog
        {
            UserId = user.Id,
            Action = "PasswordResetRequested",
            CreatedAt = now,
            OccurredAt = now
        }, ct);
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordDto dto, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Email) ||
            string.IsNullOrWhiteSpace(dto.Token) ||
            string.IsNullOrEmpty(dto.NewPassword))
            return false;

        var normalized = dto.Email.Trim().ToLowerInvariant();
        var user = await users.GetByEmailNormalizedAsync(normalized, ct);
        if (user is null)
            return false;

        if (string.Equals(user.Status, "blocked", StringComparison.OrdinalIgnoreCase))
            return false;

        var tokenHash = Sha256Hex(dto.Token.Trim());
        var now = timeProvider.GetUtcNow();

        var resetToken = await db.PasswordResetTokens
            .Where(t => t.UserId == user.Id && t.TokenHash == tokenHash)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (resetToken is null || resetToken.UsedAt is not null || resetToken.ExpiresAt <= now)
            return false;

        user.PasswordHash = passwordHasher.HashPassword(user, dto.NewPassword);
        resetToken.UsedAt = now;

        await db.PasswordResetTokens
            .Where(t => t.UserId == user.Id && t.UsedAt == null && t.Id != resetToken.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, now), ct);

        await db.SaveChangesAsync(ct);

        await activityLogs.AddAsync(new UserActivityLog
        {
            UserId = user.Id,
            Action = "PasswordResetCompleted",
            CreatedAt = now,
            OccurredAt = now
        }, ct);

        return true;
    }

    private static string Sha256Hex(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }
}
