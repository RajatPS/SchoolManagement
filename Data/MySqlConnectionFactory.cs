using MySqlConnector;

namespace SchoolManagement.Data;

public sealed class MySqlConnectionFactory(IConfiguration configuration)
{
    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

    public MySqlConnection CreateConnection() => new(_connectionString);
}
