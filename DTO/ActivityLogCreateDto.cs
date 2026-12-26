namespace Task5.DTO
{
    public sealed record ActivityLogCreateDto(
    long UserId,
    string Action,
    string? IpAddress,
    string? UserAgent,
    string? MetadataJson);
}
