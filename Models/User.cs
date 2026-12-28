namespace Task_5.Models
{
    public class User
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        public string PasswordHash { get; set; } = string.Empty;
        public string Status { get; set; } = "unverified";
        public DateTimeOffset? LastLoginAt { get; set; }

        public DateTimeOffset? LastSeenAt { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public ICollection<EmailConfirmation> EmailConfirmations { get; set; } = new List<EmailConfirmation>();

        public ICollection<UserActivityLog> ActivityLogs { get; set; } = new List<UserActivityLog>();
        public ICollection<PasswordResetToken> PasswordResetTokens { get; set; } = new List<PasswordResetToken>();
        public DateTimeOffset? LastActivityAt { get; set; }
    }
}
