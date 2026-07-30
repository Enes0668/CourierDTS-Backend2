using MediatR;
using SqlKata.Execution;
using CourierDTS.Common;
using CourierDTS.Dtos;
using CourierDTS.Features.Locations;
using CourierDTS.Models;

namespace CourierDTS.Features.Telemetry
{
    public record TelemetryBatchResult(int StoredCount, bool IsArrived, double? DistanceMeters);

    public record TelemetryBatchCommand(TelemetryBatchRequest Request) : IRequest<TelemetryBatchResult>;

    public class TelemetryBatchHandler : IRequestHandler<TelemetryBatchCommand, TelemetryBatchResult>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<TelemetryBatchHandler> _logger;

        public TelemetryBatchHandler(QueryFactory db, ILogger<TelemetryBatchHandler> logger)
        {
            _db = db;
            _logger = logger;
        }
        
        public async Task<TelemetryBatchResult> Handle(TelemetryBatchCommand command, CancellationToken cancellationToken)
        {
            var request = command.Request;
            var journeyId = request.Context.JourneyId;

            // KVKK: konum sadece aktif teslimat seferi süresince toplanır, mesai
            // dışı (InProgress olmayan bir sefere ait) konum işlenmez.
            var journey = await _db.Query("Courier_Tours").Where("Id", journeyId).FirstOrDefaultAsync<Courier_Tour>(cancellationToken: cancellationToken);
            if (journey == null || journey.Status != JourneyStatus.InProgress)
            {
                _logger.LogWarning("Telemetry batch rejected: journey {JourneyId} is not active (InProgress)", journeyId);
                return new TelemetryBatchResult(0, false, null);
            }

            // Tünel/offline kuyruktan gelen noktalar varış sırasına göre değil,
            // cihazdaki gerçek zamanına göre kaydedilmeli.
            var points = request.Payload.ActualPathSegment
                .OrderBy(p => p.Timestamp)
                .ToList();

            using var transaction = _db.Connection.BeginTransaction();
            try
            {
                if (points.Count > 0)
                {
                    // Sahte konum (mock GPS) engelleme: isFromMockProvider true olan
                    // noktalar siliniyor değil, IsSuspicious=true ile işaretleniyor.
                    var columns = new[] { "JourneyId", "CourierId", "Latitude", "Longitude", "Timestamp", "IsSuspicious" };
                    var valuesCollection = points.Select(p => new object[] { journeyId, request.Context.CourierId, p.Lat, p.Lng, p.Timestamp, p.IsFromMockProvider });

                    await _db.Query("GPS_Logs").InsertAsync(columns, valuesCollection, transaction);
                }

                // Kuryenin son bilinen konumunu güncelle (canlı haritada hızlı gösterim için).
                var lastPoint = points.LastOrDefault();
                if (lastPoint != null)
                {
                    await _db.Query("Users")
                        .Where("Id", request.Context.CourierId)
                        .Where("Role", (int)UserRole.Courier)
                        .UpdateAsync(new
                        {
                            LastLat = lastPoint.Lat,
                            LastLng = lastPoint.Lng
                        }, transaction);
                }

                transaction.Commit();

                // En son koordinat ile seferin hedefi arasındaki mesafeyi ölçüp
                // "Hedefe Vardım" butonunun otomatik çıkması için isArrived dönüyoruz -
                // frontend her telemetri isteğinin cevabından bunu okuyabilir.
                bool isArrived = false;
                double? distanceMeters = null;
                if (lastPoint != null)
                {
                    var endLocation = await _db.Query("Locations").Where("Id", journey.EndLocId).FirstOrDefaultAsync<Location>(cancellationToken: cancellationToken);
                    if (endLocation != null)
                    {
                        distanceMeters = GeoDistance.Meters(endLocation.Latitude, endLocation.Longitude, lastPoint.Lat, lastPoint.Lng);
                        isArrived = distanceMeters <= CheckLocationProximityHandler.ProximityThresholdMeters;
                    }
                }

                _logger.LogInformation("Stored {Count} telemetry points for journey {JourneyId} (isArrived {IsArrived})", points.Count, journeyId, isArrived);

                return new TelemetryBatchResult(points.Count, isArrived, distanceMeters);
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }
}
