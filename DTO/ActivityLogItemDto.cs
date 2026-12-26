namespace Task5.DTO
{
    public sealed record ActivityLogItemDto(
    long Id,
    long UserId,
    string UserEmail,
    string Action,
    DateTimeOffset CreatedAt,
    string? IpAddress);
}
