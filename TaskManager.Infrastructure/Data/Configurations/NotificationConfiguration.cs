using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManager.Core.Entities;

namespace TaskManager.Infrastructure.Data.Configurations
{
    public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
    {
        public void Configure(EntityTypeBuilder<Notification> builder)
        {
            builder.ToTable("Notifications");
            builder.HasKey(n => n.Id);
            builder.Property(n => n.Title)
                   .IsRequired()
                   .HasMaxLength(150);
            builder.Property(n => n.Message)
                   .IsRequired()
                   .HasMaxLength(1000);
            builder.Property(n => n.IsRead)
                   .IsRequired()
                   .HasDefaultValue(false);
            builder.Property(n => n.CreatedAt)
                   .HasColumnType("datetime2")
                   .HasDefaultValueSql("SYSUTCDATETIME()");
            builder.Property(n => n.Kind).HasMaxLength(40);
            builder.HasIndex(n => new { n.UserId, n.TaskId, n.Kind })
                   .IsUnique()
                   .HasFilter("[TaskId] IS NOT NULL AND [Kind] IS NOT NULL");
            builder.HasOne(n => n.User)
                   .WithMany(u => u.Notifications)
                   .HasForeignKey(n => n.UserId)
                   .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
