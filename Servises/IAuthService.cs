using static Task5.Contracts.ServiceContracts;
using Task5.DTO;

namespace Task5.Servises
{
    public interface IAuthService
    {
        Task<AuthResult> AuthenticateAsync(LoginUserDto dto, CancellationToken ct = default);
        Task<AuthResult> RegisterAsync(RegisterUserDto dto, CancellationToken ct = default);
        Task RecordLogoutAsync(long userId, CancellationToken ct = default);
        Task SendConfirmationEmailAsync(long userId, string confirmUrlTemplate, CancellationToken ct = default);
        Task<EmailConfirmationStatusDtoResult> ConfirmEmailAsync(long userId, string token, CancellationToken ct = default);
        Task ResendConfirmationAsync(string email, string confirmUrlTemplate, CancellationToken ct = default);
    }

    public sealed record EmailConfirmationStatusDtoResult(
        bool Success,
        string Message);
}
