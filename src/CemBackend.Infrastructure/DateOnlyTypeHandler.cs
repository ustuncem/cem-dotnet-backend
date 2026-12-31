using System.Data;
using Dapper;

namespace CemBackend.Infrastructure;

internal sealed class DateOnlyTypeHandler : SqlMapper.TypeHandler<DateOnly>
{
    public override DateOnly Parse(object value) => value switch
    {
        DateOnly date => date,
        DateTime timestamp => DateOnly.FromDateTime(timestamp),
        _ => throw new DataException("Expected a database date.")
    };

    public override void SetValue(IDbDataParameter parameter, DateOnly value)
    {
        parameter.DbType = DbType.Date;
        parameter.Value = value;
    }
}
