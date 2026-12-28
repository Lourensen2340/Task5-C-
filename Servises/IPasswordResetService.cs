using Task5.DTO;

namespace Task5.Servises;

public interface IPasswordResetService
{
    Task RequestPasswordResetAsync(ForgotPasswordDto dto, string resetUrlTemplate, CancellationToken ct = default);
    Task<bool> ResetPasswordAsync(ResetPasswordDto dto, CancellationToken ct = default);
}
