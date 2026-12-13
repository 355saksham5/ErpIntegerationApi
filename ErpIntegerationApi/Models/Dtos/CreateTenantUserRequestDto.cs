using System.ComponentModel.DataAnnotations;
using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Models.Dtos;

public class CreateTenantUserRequestDto
{
    public Guid TenantId { get; set; }

    [Required]
    [Phone]
    [StringLength(15, MinimumLength = 10)]
    public string MobileNumber { get; set; }

    public UserTypeEnum UserType { get; set; } = UserTypeEnum.SilverRetailer;
    public decimal TotalCreditAmount { get; set; } = 0;
}