namespace Task5.DTO
{
    public sealed record LoginUserDto(
    string Email,
    string Password,
    bool RememberMe);
}
