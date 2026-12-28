namespace Task_5.Models
{
    public class UserActivityLog
    {
        public long Id { get; set; }

        public long UserId { get; set; }

        public User User { get; set; } = null!;

        public DateTimeOffset OccurredAt { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public string Action { get; set; } = string.Empty;
        public string? IpAddress { get; set; }
    }
}
