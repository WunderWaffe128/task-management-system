using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManager.Core.Entities;

namespace TaskManager.Infrastructure.Data.Configurations
{
    public class ProjectMemberConfiguration : IEntityTypeConfiguration<ProjectMember>
    {
        public void Configure(EntityTypeBuilder<ProjectMember> builder)
        {
            builder.ToTable("ProjectMembers");

            builder.HasKey(pm => pm.Id);

            builder.HasOne(pm => pm.Project)
                   .WithMany(p => p.Members)
                   .HasForeignKey(pm => pm.ProjectId)
                   .OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(pm => pm.User)
                   .WithMany(u => u.ProjectMemberships)
                   .HasForeignKey(pm => pm.UserId)
                   .OnDelete(DeleteBehavior.NoAction);
            builder.HasIndex(pm => new { pm.ProjectId, pm.UserId })
                   .IsUnique();
            builder.Property(pm => pm.JoinedAt)
                   .HasColumnType("datetime2")
                   .HasDefaultValueSql("SYSUTCDATETIME()");
        }
    }
}
