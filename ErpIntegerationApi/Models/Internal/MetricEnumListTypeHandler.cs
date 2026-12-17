using System.Data;
using System.Text.Json;
using Dapper;

namespace ErpIntegerationApi.Models.Internal
{
    public sealed class MetricEnumListTypeHandler
        : SqlMapper.TypeHandler<List<MetricEnum>>
    {
        public override void SetValue(
            IDbDataParameter parameter,
            List<MetricEnum> value)
        {
            parameter.DbType = DbType.String;
            parameter.Value = JsonSerializer.Serialize(value ?? []);
        }

        public override List<MetricEnum> Parse(object value)
        {
            if (value is null || value == DBNull.Value)
                return [];

            var json = Convert.ToString(value);

            if (string.IsNullOrWhiteSpace(json))
                return [];

            return JsonSerializer.Deserialize<List<MetricEnum>>(json) ?? [];
        }
    }
}
