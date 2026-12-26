namespace Task5.DTO
{
    public sealed record BulkUserIdsDto(
    IReadOnlyCollection<long> UserIds);
}
