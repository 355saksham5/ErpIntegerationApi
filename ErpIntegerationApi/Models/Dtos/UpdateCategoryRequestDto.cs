using System.ComponentModel.DataAnnotations;

namespace ErpIntegerationApi.Models.Dtos
{
    public class UpdateCategoryRequestDto
    {
        public string? ImagePath { get; set; }
        public bool? IsActive { get; set; }
        public int? ProductCount { get; set; }
    }
}
