using static Task5.Contracts.ServiceContracts;
using Task5.DTO;
namespace Task5.Servises
{
    public interface IAuthService
    {
        Task<AuthResult> AuthenticateAsync(LoginUserDto dto, CancellationToken ct = default);
        Task<AuthResult> RegisterAsync(RegisterUserDto dto, CancellationToken ct = default);
        Task RecordLogoutAsync(long userId, CancellationToken ct = default);
    }
}
