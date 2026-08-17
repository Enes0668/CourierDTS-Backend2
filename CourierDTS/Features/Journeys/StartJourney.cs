using System.Text.Json;
using MediatR;
using SqlKata.Execution;
using CourierDTS.Common;
using CourierDTS.Dtos;
using CourierDTS.Models;

namespace CourierDTS.Features.Journeys
{
    public enum StartJourneyOutcome
    {
        AlreadyActive,
        InvalidStartLocation,
        InvalidEndLocation,
        Started
    }

    public record StartJourneyResult(StartJourneyOutcome Outcome, int? JourneyId);

    public record StartJourneyCommand(
        int CourierId,
        int? StartLocationId,
        double? StartLatitude,
        double? StartLongitude,
        int EndLocationId,
        List<int> MaterialIds,
        List<PlannedPathPoint> PlannedPath,
        double PlannedDistanceMeters) : IRequest<StartJourneyResult>;

    public class StartJourneyHandler : IRequestHandler<StartJourneyCommand, StartJourneyResult>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<StartJourneyHandler> _logger;

        public StartJourneyHandler(QueryFactory db, ILogger<StartJourneyHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<StartJourneyResult> Handle(StartJourneyCommand request, CancellationToken cancellationToken)
        {
            // "Kuryenin aktif bir dağıtımı varken ikinci bir dağıtıma çıkmasına API
            // tarafından izin verilmeyecektir" - 3. Kullanıcı Rolleri ve Yetkiler.
            var activeJourney = await _db.Query("Courier_Tours")
                .Where("CourierId", request.CourierId)
                .Where("Status", (int)JourneyStatus.InProgress)
                .FirstOrDefaultAsync<Courier_Tour>(cancellationToken: cancellationToken);

            if (activeJourney != null)
            {
                _logger.LogWarning("Courier {CourierId} already has an active journey {JourneyId}, rejecting new journey", request.CourierId, activeJourney.Id);
                return new StartJourneyResult(StartJourneyOutcome.AlreadyActive, null);
            }

            // Location id'leri DB'ye yazılmadan önce doğrulanıyor - aksi halde geçersiz
            // bir id, Postgres FK constraint hatasıyla yakalanmamış bir exception'a (500)
            // düşüyordu. StartLocationId opsiyonel olduğu için sadece gönderilmişse kontrol
            // ediliyor; EndLocationId her zaman zorunlu.
            if (request.StartLocationId.HasValue)
            {
                var startLocation = await _db.Query("Locations")
                    .Where("Id", request.StartLocationId.Value)
                    .FirstOrDefaultAsync<Location>(cancellationToken: cancellationToken);

                if (startLocation == null)
                {
                    _logger.LogWarning("Start journey rejected: startLocationId {StartLocationId} not found", request.StartLocationId);
                    return new StartJourneyResult(StartJourneyOutcome.InvalidStartLocation, null);
                }
            }

            var endLocation = await _db.Query("Locations")
                .Where("Id", request.EndLocationId)
                .FirstOrDefaultAsync<Location>(cancellationToken: cancellationToken);

            if (endLocation == null)
            {
                _logger.LogWarning("Start journey rejected: endLocationId {EndLocationId} not found", request.EndLocationId);
                return new StartJourneyResult(StartJourneyOutcome.InvalidEndLocation, null);
            }

            // Journey'nin hangi araçla yapıldığı, courier'ın o anki ActiveVehicleId'sinden
            // otomatik ve kalıcı olarak alınır - kurye sonradan başka bir araca geçse bile
            // bu journey'nin kaydı değişmez (bkz. Courier_Tour.VehicleId açıklaması).
            var courier = await _db.Query("Users")
                .Where("Id", request.CourierId)
                .Where("Role", (int)UserRole.Courier)
                .FirstOrDefaultAsync<User>(cancellationToken: cancellationToken);

            var newId = await _db.Query("Courier_Tours").InsertGetIdAsync<int>(new
            {
                request.CourierId,
                VehicleId = courier?.ActiveVehicleId,
                StartLocId = request.StartLocationId,
                StartLatitude = request.StartLatitude,
                StartLongitude = request.StartLongitude,
                EndLocId = request.EndLocationId,
                PlannedPath = JsonSerializer.Serialize(request.PlannedPath),
                request.PlannedDistanceMeters,
                StartTime = TurkeyTime.Now,
                Status = (int)JourneyStatus.InProgress
            }, cancellationToken: cancellationToken);

            // Kuryenin bu seferde taşıyacağını bildirdiği materyaller şimdiden bu
            // sefere bağlanıyor - SyncActions ile pickup/delivery işlendikçe zaten
            // aynı JourneyId yazılıyor, burada baştan yazmak sadece "hangi materyaller
            // bu seferin parçası" bilgisinin sefer başlar başlamaz net olmasını sağlıyor.
            if (request.MaterialIds.Count > 0)
            {
                await _db.Query("Materials")
                    .WhereIn("Id", request.MaterialIds)
                    .UpdateAsync(new { JourneyId = newId }, cancellationToken: cancellationToken);
            }

            _logger.LogInformation("Journey {JourneyId} started for courier {CourierId} (vehicle {VehicleId})", newId, request.CourierId, courier?.ActiveVehicleId);

            return new StartJourneyResult(StartJourneyOutcome.Started, newId);
        }
    }
}
