namespace Task5.DTO
{
    public sealed record UserDetailsDto(
     long Id,
     string Name,
     string Email,
     string Status,
     DateTimeOffset CreatedAt,
     DateTimeOffset? LastLoginAt,
     DateTimeOffset? LastActivityAt);
}
