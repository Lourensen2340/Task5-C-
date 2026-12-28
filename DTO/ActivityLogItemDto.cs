namespace Task5.DTO
{
    public sealed record ActivityLogItemDto(
        long Id,
        long UserId,
        string UserEmail,
        string Action,
        DateTimeOffset CreatedAt,
        string? IpAddress)
    {
        public ActivityLogItemDto(long id, long userId, string userEmail, string action, DateTimeOffset createdAt)
            : this(id, userId, userEmail, action, createdAt, null)
        {
        }
    }
}
