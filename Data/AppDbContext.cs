using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography.X509Certificates;
using Task_5.Models;

namespace Task5.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<EmailConfirmation> EmailConfirmations => Set<EmailConfirmation>();
        public DbSet<UserActivityLog> UserActivityLogs => Set<UserActivityLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("users");
                entity.HasKey(u => u.Id);

                entity.Property(u => u.Id).HasColumnName("id");
                entity.Property(u => u.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
                entity.Property(u => u.Email).HasColumnName("email").HasMaxLength(320).IsRequired();
                entity.Property(u => u.PasswordHash).HasColumnName("password_hash").IsRequired();
                entity.Property(u => u.Status)
                      .HasColumnName("status")
                      .HasMaxLength(20)
                      .HasDefaultValue("unverified")
                      .IsRequired();
                entity.Property(u => u.LastLoginAt).HasColumnName("last_login_at");
                entity.Property(u => u.LastSeenAt).HasColumnName("last_seen_at");
                entity.Property(u => u.LastActivityAt).HasColumnName("last_activity_at");
                entity.Property(u => u.CreatedAt)
                      .HasColumnName("created_at")
                      .HasDefaultValueSql("NOW()")
                      .IsRequired();

                // ”никальный индекс по email в нижнем регистре (в PostgreSQL)
                entity.HasIndex(u => u.Email)
                      .HasDatabaseName("ix_users_email_lower")
                      .HasMethod("btree")
                      .IsUnique();

                entity.HasIndex(u => u.LastLoginAt)
                      .HasDatabaseName("ix_users_last_login_at");
            });

            modelBuilder.Entity<EmailConfirmation>(entity =>
            {
                entity.ToTable("email_confirmations");
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.UserId).HasColumnName("user_id").IsRequired();
                entity.Property(e => e.TokenHash).HasColumnName("token_hash").IsRequired();
                entity.Property(e => e.ExpiresAt).HasColumnName("expires_at").IsRequired();
                entity.Property(e => e.UsedAt).HasColumnName("used_at");
                entity.Property(e => e.CreatedAt)
                      .HasColumnName("created_at")
                      .HasDefaultValueSql("NOW()")
                      .IsRequired();

                entity.HasIndex(e => e.TokenHash)
                      .HasDatabaseName("ix_email_confirmations_token_hash")
                      .IsUnique();

                entity.HasIndex(e => e.UserId)
                      .HasDatabaseName("ix_email_confirmations_user_id");

                entity.HasOne(e => e.User)
                      .WithMany(u => u.EmailConfirmations)
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<UserActivityLog>(entity =>
            {
                entity.ToTable("user_activity_logs");
                entity.HasKey(a => a.Id);

                entity.Property(a => a.Id).HasColumnName("id");
                //entity.Property(u => u.LastActivityAt).HasColumnName("last_activity_at");
                entity.Property(a => a.UserId).HasColumnName("user_id").IsRequired();
                entity.Property(a => a.OccurredAt)
                      .HasColumnName("occurred_at")
                      .HasDefaultValueSql("NOW()")
                      .IsRequired();

                entity.HasIndex(a => new { a.UserId, a.OccurredAt })
                      .HasDatabaseName("ix_user_activity_logs_user_occurred");

                entity.HasOne(a => a.User)
                      .WithMany(u => u.ActivityLogs)
                      .HasForeignKey(a => a.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
                //modelBuilder.Entity<UserActivityLog>().Ignore(x => x.LastActivityAt);
                modelBuilder.Entity<UserActivityLog>().Ignore("LastActivityAt");
            });
        }
    }
}

