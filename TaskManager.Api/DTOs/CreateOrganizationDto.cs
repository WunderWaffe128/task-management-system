using System.ComponentModel.DataAnnotations;
namespace TaskManager.Api.DTOs
{
    public class CreateOrganizationDto
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
    }
}
