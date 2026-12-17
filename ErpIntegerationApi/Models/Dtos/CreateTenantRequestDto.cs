using System.ComponentModel.DataAnnotations;
using static ErpIntegerationApi.Helpers.Constants;

namespace ErpIntegerationApi.Models.Dtos
{
    public class CreateTenantRequestDto
    {
        [Required]
        [StringLength(150, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [StringLength(250)] 
        public string? Address { get; set; } = DefaultLocation;
    }
}
