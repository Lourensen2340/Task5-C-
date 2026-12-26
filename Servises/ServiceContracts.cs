using Task_5.Contracts;

namespace Task5.Servises
{
    public interface ServiceContracts
    {
    public sealed record AuthResult(
    bool Success,
        UserDetailsDto? User = null,
    string? ErrorMessage = null);

        

        
    }
}
