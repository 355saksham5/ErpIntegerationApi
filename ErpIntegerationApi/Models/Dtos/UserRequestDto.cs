using System.ComponentModel.DataAnnotations;

namespace ErpIntegerationApi.Models.Dtos;

public class UserRequestDto
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(15, MinimumLength = 10)]
    public string MobNo { get; set; } = string.Empty;

    [StringLength(250)] 
    public string? Location { get; set; }
}