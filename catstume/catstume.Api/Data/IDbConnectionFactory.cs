using System.Threading.Tasks;
using Npgsql;

namespace catstume.Api.Data
{
    public interface IDbConnectionFactory
    {
        NpgsqlConnection CreateConnection();
        Task<NpgsqlConnection> OpenConnectionAsync();
    }
}
