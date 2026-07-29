using System.Data;
using Dapper;

namespace CourierDTS.Data
{
    // Npgsql, DATE kolonlarını Dapper'a DateTime olarak veriyor; Dapper'ın varsayılan
    // dönüştürücüsü DateTime -> DateOnly cast'ini desteklemiyor (InvalidCastException).
    // Bu handler köprü görevi görüyor - DateOnly/DateOnly? kullanan her model
    // (ör. User.DateOfBirth) için gerekli.
    public class DateOnlyTypeHandler : SqlMapper.TypeHandler<DateOnly>
    {
        public override DateOnly Parse(object value) => DateOnly.FromDateTime((DateTime)value);

        public override void SetValue(IDbDataParameter parameter, DateOnly value) => parameter.Value = value.ToDateTime(TimeOnly.MinValue);
    }
}
