namespace Task5.DTO
{
    public sealed record EmailConfirmationCreateDto(
    long UserId,
    string TokenHash,
    DateTimeOffset ExpiresAt);
}
