using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Models.Dtos;

public class UpdateTenantUserRequestDto
{
    public UserTypeEnum UserType { get; set; }
    public decimal TotalCreditAmount { get; set; } = 0;
    public bool ShouldBePromoted { get; set; } = false;
}