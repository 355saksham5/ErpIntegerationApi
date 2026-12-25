using System.ComponentModel.DataAnnotations;
using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Models.Dtos;

public sealed class CreateSalesBillRequestDto
{
    [Required]
    public Guid RequestId { get; set; }

    [Required]
    [StringLength(150, MinimumLength = 1)]
    public string CustomerName { get; set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(UserTypeEnum))]
    public UserTypeEnum CustomerType { get; set; } = UserTypeEnum.Customer;

    [Required]
    public DateOnly BillDate { get; set; } =
        DateOnly.FromDateTime(DateTime.Today);

    [Required]
    [MinLength(1, ErrorMessage = "At least one product is required.")]
    public List<CreateSalesBillItemRequestDto> Items { get; set; } = [];
}

public sealed class CreateSalesBillItemRequestDto
{
    [Required]
    [StringLength(100)]
    public string ProductId { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.0001", "999999999")]
    public decimal Quantity { get; set; }

    [Required]
    [EnumDataType(typeof(MetricEnum))]
    public MetricEnum Unit { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal? MarginPercent { get; set; }
}