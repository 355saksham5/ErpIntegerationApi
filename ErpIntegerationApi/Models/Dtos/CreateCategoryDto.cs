using System.ComponentModel.DataAnnotations;

namespace ErpIntegerationApi.Models.Dtos
{
    public class CreateCategoryDto
    {
        [Required]
        [StringLength(150, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        public string? ImagePath { get; set; }
    }
}
