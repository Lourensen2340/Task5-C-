using System.Security.Cryptography;
using System.Text;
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
        IEmailConfirmationRepository emailConfirmations,
        IEmailSender emailSender,
        IPasswordHasher<User> passwordHasher,
        TimeProvider timeProvider) : IAuthService
    {
        public async Task<AuthResult> AuthenticateAsync(LoginUserDto dto, CancellationToken ct = default)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await users.GetByEmailNormalizedAsync(normalizedEmail, ct);

            if (user is null)
                return AuthResult.Fail("Invalid e-mail or password.");

            if (string.Equals(user.Status, "blocked", StringComparison.OrdinalIgnoreCase))
                return AuthResult.Fail("This account is blocked.");

            var verifyResult = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
            if (verifyResult == PasswordVerificationResult.Failed)
                return AuthResult.Fail("Invalid e-mail or password.");

            var now = timeProvider.GetUtcNow();
            user.LastLoginAt = now;
            user.LastActivityAt = now;
            user.LastSeenAt = now;

            await activityLogs.AddAsync(new UserActivityLog
            {
                UserId = user.Id,
                Action = "Login",
                CreatedAt = now,
                OccurredAt = now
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
            var name = dto.Name.Trim();
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();

            if (name.Length is < 1 or > 200)
                return AuthResult.Fail("Name must contain 1 to 200 characters.");

            if (normalizedEmail.Length is < 3 or > 320 || !normalizedEmail.Contains('@'))
                return AuthResult.Fail("Enter a valid e-mail.");

            // important: any non-empty password is allowed, even one character.
            if (string.IsNullOrEmpty(dto.Password))
                return AuthResult.Fail("Password must not be empty.");

            // note: uniqueness is guaranteed by the unique index in the database, not by this pre-check.
            var now = timeProvider.GetUtcNow();
            var user = new User
            {
                Name = name,
                Email = normalizedEmail,
                Status = "unverified",
                CreatedAt = now,
                LastActivityAt = now
            };
            user.PasswordHash = passwordHasher.HashPassword(user, dto.Password);

            try
            {
                await users.AddAsync(user, ct);
            }
            catch (DbUpdateException)
            {
                // nota bene: concurrent inserts of the same e-mail fail on the unique index.
                return AuthResult.Fail("A user with this e-mail already exists.");
            }

            await activityLogs.AddAsync(new UserActivityLog
            {
                UserId = user.Id,
                Action = "Register",
                CreatedAt = now,
                OccurredAt = now
            }, ct);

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
                CreatedAt = now,
                OccurredAt = now
            }, ct);
        }

        public async Task SendConfirmationEmailAsync(long userId, string confirmUrlTemplate, CancellationToken ct = default)
        {
            var user = await users.GetByIdAsync(userId, ct);
            if (user is null)
                return;

            await IssueAndSendConfirmationAsync(user, confirmUrlTemplate, ct);
        }

        public async Task ResendConfirmationAsync(string email, string confirmUrlTemplate, CancellationToken ct = default)
        {
            var normalizedEmail = email.Trim().ToLowerInvariant();
            var user = await users.GetByEmailNormalizedAsync(normalizedEmail, ct);
            if (user is null)
                return;

            if (string.Equals(user.Status, "active", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(user.Status, "blocked", StringComparison.OrdinalIgnoreCase))
                return;

            await IssueAndSendConfirmationAsync(user, confirmUrlTemplate, ct);
        }

        public async Task<EmailConfirmationStatusDtoResult> ConfirmEmailAsync(
            long userId,
            string token,
            CancellationToken ct = default)
        {
            if (userId <= 0 || string.IsNullOrWhiteSpace(token))
                return new EmailConfirmationStatusDtoResult(false, "The confirmation link is invalid.");

            var tokenHash = Sha256Hex(token.Trim());
            var confirmation = await emailConfirmations.GetByTokenHashAsync(tokenHash, ct);
            var now = timeProvider.GetUtcNow();

            if (confirmation is null || confirmation.UserId != userId)
                return new EmailConfirmationStatusDtoResult(false, "The confirmation link is invalid.");

            if (confirmation.UsedAt is not null || confirmation.ConfirmedAt is not null)
                return new EmailConfirmationStatusDtoResult(true, "E-mail is already confirmed. You can sign in.");

            if (confirmation.ExpiresAt <= now)
                return new EmailConfirmationStatusDtoResult(false, "The confirmation link has expired. Request a new e-mail.");

            var user = confirmation.User;
            await emailConfirmations.MarkConfirmedAsync(confirmation.Id, now, ct);

            // important: blocked stays blocked; only unverified becomes active.
            if (!string.Equals(user.Status, "blocked", StringComparison.OrdinalIgnoreCase))
                user.Status = "active";

            user.LastActivityAt = now;
            await db.SaveChangesAsync(ct);

            await activityLogs.AddAsync(new UserActivityLog
            {
                UserId = user.Id,
                Action = "EmailConfirmed",
                CreatedAt = now,
                OccurredAt = now
            }, ct);

            return new EmailConfirmationStatusDtoResult(true, "E-mail confirmed. You can sign in now.");
        }

        private async Task IssueAndSendConfirmationAsync(User user, string confirmUrlTemplate, CancellationToken ct)
        {
            var now = timeProvider.GetUtcNow();
            await emailConfirmations.InvalidateActiveForUserAsync(user.Id, now, ct);

            var rawToken = CreateToken();
            var confirmation = new EmailConfirmation
            {
                UserId = user.Id,
                TokenHash = Sha256Hex(rawToken),
                ExpiresAt = now.AddHours(24),
                CreatedAt = now
            };

            await emailConfirmations.AddAsync(confirmation, ct);
            await db.SaveChangesAsync(ct);

            var confirmLink = confirmUrlTemplate
                .Replace("{userId}", Uri.EscapeDataString(user.Id.ToString()))
                .Replace("{token}", Uri.EscapeDataString(rawToken));

            var body = $"""
                <p>Здравствуйте, {System.Net.WebUtility.HtmlEncode(user.Name)}!</p>
                <p>Подтвердите e-mail для аккаунта <b>{System.Net.WebUtility.HtmlEncode(user.Email)}</b>.</p>
                <p><a href="{confirmLink}">Подтвердить e-mail</a></p>
                <p>Ссылка действует 24 часа.</p>
                """;

            await emailSender.SendAsync(user.Email, "Подтверждение e-mail", body, ct);

            await activityLogs.AddAsync(new UserActivityLog
            {
                UserId = user.Id,
                Action = "EmailConfirmationSent",
                CreatedAt = now,
                OccurredAt = now
            }, ct);
        }

        private static string CreateToken() =>
            Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');

        private static string Sha256Hex(string input)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes);
        }
    }
}
