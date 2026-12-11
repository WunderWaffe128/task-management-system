using System.ComponentModel.DataAnnotations;

namespace TaskManager.Api.DTOs
{
    public class CreateOrganizationApplicationDto
    {
        [Range(1, int.MaxValue)]
        public int OrganizationId { get; set; }
        [StringLength(1000)]
        public string? Message { get; set; }
    }
}
