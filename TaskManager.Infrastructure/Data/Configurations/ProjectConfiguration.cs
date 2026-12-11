
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManager.Core.Entities;

namespace TaskManager.Infrastructure.Data.Configurations
{
    public class ProjectConfiguration : IEntityTypeConfiguration<Project>
    {
        public void Configure(EntityTypeBuilder<Project> builder)
        {
            builder.HasKey(p => p.Id);
            builder.Property(p => p.Title)
                   .IsRequired()
                   .HasMaxLength(150);
            builder.Property(p => p.Description)
                   .IsRequired();
            builder.Property(p => p.Status)
                   .IsRequired()
                   .HasMaxLength(50)
                   .HasDefaultValue("Active");
            builder.Property(p => p.CreatedDate)
                   .HasColumnType("datetime")
                   .HasDefaultValueSql("GETDATE()");
            builder.Property(p => p.StartDate).HasColumnType("datetime2");
            builder.Property(p => p.Deadline).HasColumnType("datetime2");
            builder.Property(p => p.Color)
                   .IsRequired()
                   .HasMaxLength(20)
                   .HasDefaultValue("#6366f1");
            builder.Property(p => p.OrganizationId)
                   .IsRequired();
            builder.HasMany(p => p.Tasks)
                   .WithOne(t => t.Project)
                   .HasForeignKey(t => t.ProjectId)
                   .OnDelete(DeleteBehavior.Cascade);
            builder.ToTable("Project", table =>
            {
                table.HasCheckConstraint(
                    "CK_Project_Status",
                    "[Status] IN ('Planning','Active','On Hold','Completed','Cancelled')");
            });
        }
    }
}
