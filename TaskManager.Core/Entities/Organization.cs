using System;
using System.Collections.Generic;
using System.Text;

namespace TaskManager.Core.Entities
{
    public class Organization
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime? CreateDate { get; set; }
        public ICollection<User> Users { get; set; } = new List<User>();
        public ICollection<Project> Projects { get; set; } = new List<Project>();
        public int? OwnerId { get; set; }
        public User? Owner { get; set; }
        public string NormalizedName { get; set; } = string.Empty;
        public string? LogoPath { get; set; }
        public ICollection<OrganizationApplication> OrganizationApplications { get; set; } = new List<OrganizationApplication>();

    }
}
