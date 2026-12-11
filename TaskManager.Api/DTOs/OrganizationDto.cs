namespace TaskManager.Api.DTOs
{
    public class OrganizationDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime? CreateDate { get; set; }
        public string? OwnerName { get; set; }
        public string? OwnerAvatarUrl { get; set; }
        public int EmployeeCount { get; set; }
        public int ProjectCount { get; set; }
    }
}
