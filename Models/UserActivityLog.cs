using System.ComponentModel.DataAnnotations.Schema;
namespace Task_5.Models
{
    public class UserActivityLog
    {
        public long Id { get; set; }

        public long UserId { get; set; }

        public User User { get; set; } = null!;

        public DateTimeOffset OccurredAt { get; set; }
        public DateTimeOffset CreatedAt { get; internal set; }
        public string Action { get; internal set; }
        public string? IpAddress { get; internal set; }
        //public object LastActivityAt { get; internal set; }

        //[NotMapped]
        //public object? LastActivityAt { get; set; }
    }
}
