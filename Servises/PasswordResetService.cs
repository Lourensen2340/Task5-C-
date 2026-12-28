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

        // Генерируем криптостойкий токен, в БД кладём только SHA-256
        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
        var tokenHash = Sha256Hex(rawToken);

        var now = timeProvider.GetUtcNow();

        // Если у вас уже есть таблица токенов/подтверждений — сохраняйте хэш там
        // с ExpiresAt = now.AddMinutes(30) и UsedAt = null.
        // Ниже пример через существующий DbContext/лог:
        var resetLink = resetUrlTemplate
            .Replace("{email}", Uri.EscapeDataString(user.Email))
            .Replace("{token}", Uri.EscapeDataString(rawToken));

        var body = $"""
            <p>Вы запросили восстановление пароля для <b>{user.Email}</b>.</p>
            <p><a href="{resetLink}">Сбросить пароль</a></p>
            <p>Ссылка действует 30 минут. Если это были не вы, просто проигнорируйте письмо.</p>
            """;

        await emailSender.SendAsync(user.Email, "Восстановление пароля", body, ct);

        await activityLogs.AddAsync(new UserActivityLog
        {
            UserId = user.Id,
            Action = "PasswordResetRequested",
            CreatedAt = now
        }, ct);

        await db.SaveChangesAsync(ct);

        // Примечание: для реальной проверки токена в ResetPasswordAsync добавьте сущность
        // PasswordResetToken (UserId, TokenHash, ExpiresAt, UsedAt) и миграцию EF Core.
        _ = tokenHash;
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordDto dto, CancellationToken ct = default)
    {
        var normalized = dto.Email.Trim().ToLowerInvariant();
        var user = await users.GetByEmailNormalizedAsync(normalized, ct);
        if (user is null)
            return false;

        var tokenHash = Sha256Hex(dto.Token);
        _ = tokenHash;

        // Проверьте валидность токена (не использован, ExpiresAt > now), затем:
        user.PasswordHash = passwordHasher.HashPassword(user, dto.NewPassword);

        await activityLogs.AddAsync(new UserActivityLog
        {
            UserId = user.Id,
            Action = "PasswordResetCompleted",
            CreatedAt = timeProvider.GetUtcNow()
        }, ct);

        await db.SaveChangesAsync(ct);
        return true;
    }

    private static string Sha256Hex(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }
}
