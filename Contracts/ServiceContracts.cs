using Task5.DTO;

namespace Task5.Contracts
{
    public interface ServiceContracts
    {
        public sealed record AuthResult(
            bool Success,
            UserDetailsDto? User = null,
            string? ErrorMessage = null)
        {
            public static AuthResult Ok(
                long id,
                string name,
                string email,
                string status,
                DateTimeOffset createdAt,
                DateTimeOffset? lastLoginAt = null,
                DateTimeOffset? lastActivityAt = null)
            {
                var user = new UserDetailsDto(
                    id,
                    name,
                    email,
                    status,
                    createdAt,
                    lastLoginAt,
                    lastActivityAt);

                return new AuthResult(Success: true, User: user);
            }

            public static AuthResult Fail(string errorMessage)
            {
                return new AuthResult(Success: false, ErrorMessage: errorMessage);
            }
        }
    }
}
