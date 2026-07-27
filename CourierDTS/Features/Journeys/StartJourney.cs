using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Journeys
{
    // null dönüşü: kuryenin zaten InProgress bir seferi var, yenisine izin verilmiyor
    // ("Kuryenin aktif bir dağıtımı varken ikinci bir dağıtıma çıkmasına API
    // tarafından izin verilmeyecektir" - 3. Kullanıcı Rolleri ve Yetkiler).
    public record StartJourneyCommand(int CourierId, int StartLocationId, int EndLocationId) : IRequest<int?>;

    public class StartJourneyHandler : IRequestHandler<StartJourneyCommand, int?>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<StartJourneyHandler> _logger;

        public StartJourneyHandler(QueryFactory db, ILogger<StartJourneyHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<int?> Handle(StartJourneyCommand request, CancellationToken cancellationToken)
        {
            var activeJourney = await _db.Query("Courier_Tours")
                .Where("CourierId", request.CourierId)
                .Where("Status", (int)JourneyStatus.InProgress)
                .FirstOrDefaultAsync<Courier_Tour>(cancellationToken: cancellationToken);

            if (activeJourney != null)
            {
                _logger.LogWarning("Courier {CourierId} already has an active journey {JourneyId}, rejecting new journey", request.CourierId, activeJourney.Id);
                return null;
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
                EndLocId = request.EndLocationId,
                StartTime = DateTime.UtcNow,
                Status = (int)JourneyStatus.InProgress
            }, cancellationToken: cancellationToken);

            _logger.LogInformation("Journey {JourneyId} started for courier {CourierId} (vehicle {VehicleId})", newId, request.CourierId, courier?.ActiveVehicleId);

            return newId;
        }
    }
}
