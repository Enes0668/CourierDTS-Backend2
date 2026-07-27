using Dapper;

namespace CourierDTS.Data
{
    // KVKK Uyumluluğu: ham GPS konum kayıtları 90 gün sonunda otomatik silinir
    // (veri minimizasyonu). Günde bir kez çalışır - açılışta hemen bir kez, sonra
    // her 24 saatte bir tekrar dener.
    public class TelemetryRetentionService : BackgroundService
    {
        private const int RetentionDays = 90;
        private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

        private readonly IDbConnectionFactory _connectionFactory;
        private readonly ILogger<TelemetryRetentionService> _logger;

        public TelemetryRetentionService(IDbConnectionFactory connectionFactory, ILogger<TelemetryRetentionService> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var connection = _connectionFactory.CreateOpenConnection();
                    var deleted = await connection.ExecuteAsync(
                        "DELETE FROM \"TelemetryLogs\" WHERE \"Timestamp\" < NOW() - make_interval(days => @RetentionDays)",
                        new { RetentionDays });

                    if (deleted > 0)
                        _logger.LogInformation("Telemetry retention: deleted {Count} GPS points older than {Days} days", deleted, RetentionDays);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Telemetry retention cleanup failed");
                }

                try
                {
                    await Task.Delay(Interval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
