using System.Data;

namespace CourierDTS.Data
{
    public interface IDbConnectionFactory
    {
        IDbConnection CreateOpenConnection();
    }
}
