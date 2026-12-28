namespace Task5.DTO
{
    public sealed record ResetPasswordDto(string Email, string Token, string NewPassword);
}
