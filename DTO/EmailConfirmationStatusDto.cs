namespace Task5.DTO
{
    public sealed record EmailConfirmationStatusDto(
    bool IsValid,
    string Outcome,
    string? Email);
}
