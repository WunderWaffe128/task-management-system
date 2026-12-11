using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManager.Core.Entities;

namespace TaskManager.Infrastructure.Data.Configurations
{
    public class OrganizationApplicationConfiguration
        : IEntityTypeConfiguration<OrganizationApplication>
    {
        public void Configure(EntityTypeBuilder<OrganizationApplication> builder)
        {
            builder.ToTable("OrganizationApplications");
            builder.HasKey(a => a.Id);
            builder.Property(a => a.Message)
                   .HasMaxLength(1000);
            builder.Property(a => a.Status)
                   .IsRequired()
                   .HasMaxLength(20)
                   .HasDefaultValue("Pending");
            builder.Property(a => a.CreatedAt)
                   .HasColumnType("datetime2")
                   .HasDefaultValueSql("SYSUTCDATETIME()");
            builder.Property(a => a.ReviewedAt)
                   .HasColumnType("datetime2");
            builder.HasOne(a => a.User)
                   .WithMany(u => u.OrganizationApplications)
                   .HasForeignKey(a => a.UserId)
                   .OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(a => a.Organization)
                   .WithMany(o => o.OrganizationApplications)
                   .HasForeignKey(a => a.OrganizationId)
                   .OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(a => a.ReviewedBy)
                   .WithMany()
                   .HasForeignKey(a => a.ReviewedById)
                   .OnDelete(DeleteBehavior.NoAction);
            builder.HasIndex(a => new { a.UserId, a.OrganizationId })
                   .IsUnique()
                   .HasFilter("[Status] = 'Pending'");
        }
    }
}
