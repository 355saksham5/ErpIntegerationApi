using static ErpIntegerationApi.Helpers.Constants;

namespace ErpIntegerationApi.Models.External;

public class User
{
    public string MobNo { get; set; }
    public string Name { get; set; }
    public string Location { get; set; } = DefaultLocation;
}