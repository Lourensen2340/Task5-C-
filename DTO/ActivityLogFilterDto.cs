namespace Task5.DTO
{
    public sealed record ActivityLogFilterDto(
    long? UserId = null,
    string? Action = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    int Page = 1,
    int PageSize = 50);
}
