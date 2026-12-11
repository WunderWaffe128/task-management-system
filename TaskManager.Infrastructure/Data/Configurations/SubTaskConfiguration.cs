
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManager.Core.Entities;

namespace TaskManager.Infrastructure.Data.Configurations
{
    public class SubTaskConfiguration : IEntityTypeConfiguration<SubTask>
    {
        public void Configure(EntityTypeBuilder<SubTask> builder)
        {
            builder.HasKey(s => s.Id);
            builder.Property(s => s.Title)
                   .IsRequired()
                   .HasMaxLength(255);
            builder.Property(s => s.Description)
                   .IsRequired();
            builder.Property(s => s.Status)
                   .IsRequired()
                   .HasMaxLength(50)
                   .HasDefaultValue("To Do");
            builder.Property(s => s.Deadline)
                   .HasColumnType("datetime");
            builder.Property(s => s.EstimatedHours)
                   .HasPrecision(10, 2);
            builder.HasOne(s => s.Assignee)
                   .WithMany()
                   .HasForeignKey(s => s.AssigneeId)
                   .OnDelete(DeleteBehavior.NoAction);
            builder.ToTable("SubTasks", table =>
            {
                table.HasCheckConstraint(
                    "CK_SubTask_Status",
                    "[Status] IN ('To Do','In Progress','Done')");
                table.HasCheckConstraint(
                    "CK_SubTask_EstimatedHours",
                    "[EstimatedHours] IS NULL OR [EstimatedHours] >= 0");
            });
        }
    }
}
