using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Task5.Data;
using Task5.DTO;
using Task5.repo;
using Task_5.Models;
using static Task5.Contracts.ServiceContracts;

namespace Task5.Servises
{
    public sealed class AuthService(
        AppDbContext db,
        IUserRepository users,
        IUserActivityLogRepository activityLogs,
        IPasswordHasher<User> passwordHasher,
        TimeProvider timeProvider) : IAuthService
    {
        public async Task<AuthResult> AuthenticateAsync(LoginUserDto dto, CancellationToken ct = default)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await users.GetByEmailNormalizedAsync(normalizedEmail, ct);

            if (user is null)
                return new AuthResult(
                    Success: false,
                    ErrorMessage: "Неверный e-mail или пароль.");

            if (string.Equals(user.Status, "blocked", StringComparison.OrdinalIgnoreCase))
                return AuthResult.Fail("Аккаунт заблокирован.");

            var verifyResult = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
            if (verifyResult == PasswordVerificationResult.Failed)
                return new AuthResult(
                    Success: false,
                    ErrorMessage: "Неверный e-mail или пароль.");

            var now = timeProvider.GetUtcNow();
            user.LastLoginAt = now;
            user.LastActivityAt = now;

            await activityLogs.AddAsync(new UserActivityLog
            {
                UserId = user.Id,
                Action = "Login",
                CreatedAt = now
            }, ct);

            await db.SaveChangesAsync(ct);

            return AuthResult.Ok(
                user.Id,
                user.Name,
                user.Email,
                user.Status,
                user.CreatedAt,
                user.LastLoginAt,
                user.LastActivityAt);
        }

        public async Task<AuthResult> RegisterAsync(RegisterUserDto dto, CancellationToken ct = default)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var exists = await users.GetByEmailNormalizedAsync(normalizedEmail, ct);
            if (exists is not null)
                return AuthResult.Fail("Пользователь с таким e-mail уже существует.");

            var now = timeProvider.GetUtcNow();
            var user = new User
            {
                Name = dto.Name.Trim(),
                Email = normalizedEmail,
                Status = "unverified",
                CreatedAt = now
            };
            user.PasswordHash = passwordHasher.HashPassword(user, dto.Password);

            await users.AddAsync(user, ct);
            await db.SaveChangesAsync(ct);

            await activityLogs.AddAsync(new UserActivityLog
            {
                UserId = user.Id,
                Action = "Register",
                CreatedAt = now
            }, ct);

            await db.SaveChangesAsync(ct);

            return AuthResult.Ok(
                user.Id,
                user.Name,
                user.Email,
                user.Status,
                user.CreatedAt,
                user.LastLoginAt,
                user.LastActivityAt);
        }

        public async Task RecordLogoutAsync(long userId, CancellationToken ct = default)
        {
            var now = timeProvider.GetUtcNow();
            await activityLogs.AddAsync(new UserActivityLog
            {
                UserId = userId,
                Action = "Logout",
                CreatedAt = now
            }, ct);

            await db.SaveChangesAsync(ct);
        }
    }
}
