namespace Task5.DTO
{
    public sealed record UserListItemDto(
        long Id,
        string Name,
        string Email,
        string Status,
        bool EmailConfirmed,
        DateTimeOffset CreatedAt,
        DateTimeOffset? LastLoginAt,
        DateTimeOffset? LastActivityAt);
}
