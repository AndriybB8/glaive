using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyPlanner.Domain.Notifications;
using StudyPlanner.Domain.Users;

namespace StudyPlanner.Infrastructure.Persistence;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications", table =>
            table.HasCheckConstraint("ck_notifications_type", "type IN ('UpcomingTask', 'UpcomingEvent')"));

        builder.HasKey(n => n.Id).HasName("pk_notifications");
        builder.Property(n => n.Id).HasColumnName("id").ValueGeneratedNever();

        builder.Property(n => n.UserId).HasColumnName("user_id");
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .HasConstraintName("fk_notifications_users_user_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(n => n.UserId).HasDatabaseName("ix_notifications_user_id");

        builder.HasIndex(n => new { n.UserId, n.SourceKey }).IsUnique().HasDatabaseName("ux_notifications_user_id_source_key");

        builder.HasIndex(n => new { n.UserId, n.IsImportant, n.CreatedAt }).HasDatabaseName("ix_notifications_user_id_is_important_created_at");

        builder.Property(n => n.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(20);

        builder.Property(n => n.SourceKey).HasColumnName("source_key").HasMaxLength(Notification.SourceKeyMaxLength);

        builder.Property(n => n.Message).HasColumnName("message").HasMaxLength(Notification.MessageMaxLength);

        builder.Property(n => n.IsImportant).HasColumnName("is_important");

        builder.Property(n => n.CreatedAt).HasColumnName("created_at");
        builder.Property(n => n.ReadAt).HasColumnName("read_at");
    }
}
