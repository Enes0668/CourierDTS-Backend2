using Dapper;

namespace CourierDTS.Data
{
    // EF Core migration'larının yerini alıyor: uygulama başlarken schema.sql'i
    // çalıştırır. Script idempotent (CREATE TABLE/INDEX IF NOT EXISTS, DO bloklarıyla
    // korunan ADD CONSTRAINT) olduğu için her başlangıçta güvenle tekrar çalıştırılabilir.
    public static class DbSchemaInitializer
    {
        public static async Task ApplyAsync(IDbConnectionFactory connectionFactory, ILogger logger)
        {
            var scriptPath = Path.Combine(AppContext.BaseDirectory, "Data", "schema.sql");
            var script = await File.ReadAllTextAsync(scriptPath);

            logger.LogInformation("Applying database schema (schema.sql)...");

            using var connection = connectionFactory.CreateOpenConnection();
            await connection.ExecuteAsync(script);

            logger.LogInformation("Database schema applied successfully.");
        }
    }
}
