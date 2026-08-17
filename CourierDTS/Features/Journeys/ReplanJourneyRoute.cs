using System.Text.Json;
using MediatR;
using SqlKata.Execution;
using CourierDTS.Dtos;
using CourierDTS.Models;

namespace CourierDTS.Features.Journeys
{
    public enum ReplanJourneyRouteOutcome
    {
        NotFound,
        NotInProgress,
        InvalidEndLocation,
        Replanned
    }

    // Kurye planlanan rotadan sapıp farklı bir yol tercih ettiğinde çağrılır -
    // frontend'in yeniden çizdiği güzergah, seferin GÜNCEL planı olarak üzerine
    // yazılır. Bu birden fazla kez tekrarlanabilir (her sapmada yeniden). Not:
    // PlannedDistanceMeters her seferinde güncellendiği için, sefer sonundaki
    // sapma yüzdesi (DistanceDeviationPercent) her zaman EN SON kabul edilen
    // plana göre hesaplanır, seferin en başındaki ilk plana göre değil.
    // EndLocationId opsiyonel: kurye günün sonraki durağına geçtiğinde gönderilir,
    // gönderilmezse (null) mevcut EndLocId'ye dokunulmaz.
    public record ReplanJourneyRouteCommand(int JourneyId, List<PlannedPathPoint> PlannedPath, double PlannedDistanceMeters, int? EndLocationId) : IRequest<ReplanJourneyRouteOutcome>;

    public class ReplanJourneyRouteHandler : IRequestHandler<ReplanJourneyRouteCommand, ReplanJourneyRouteOutcome>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<ReplanJourneyRouteHandler> _logger;

        public ReplanJourneyRouteHandler(QueryFactory db, ILogger<ReplanJourneyRouteHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<ReplanJourneyRouteOutcome> Handle(ReplanJourneyRouteCommand request, CancellationToken cancellationToken)
        {
            var journey = await _db.Query("Courier_Tours").Where("Id", request.JourneyId).FirstOrDefaultAsync<Courier_Tour>(cancellationToken: cancellationToken);
            if (journey == null)
                return ReplanJourneyRouteOutcome.NotFound;

            if (journey.Status != JourneyStatus.InProgress)
                return ReplanJourneyRouteOutcome.NotInProgress;

            // Geçersiz bir endLocationId DB'ye yazılmadan önce doğrulanıyor - aksi halde
            // Postgres FK constraint hatasıyla yakalanmamış bir exception'a (500) düşüyordu.
            if (request.EndLocationId.HasValue)
            {
                var endLocation = await _db.Query("Locations")
                    .Where("Id", request.EndLocationId.Value)
                    .FirstOrDefaultAsync<Location>(cancellationToken: cancellationToken);

                if (endLocation == null)
                {
                    _logger.LogWarning("Replan rejected for journey {JourneyId}: endLocationId {EndLocationId} not found", request.JourneyId, request.EndLocationId);
                    return ReplanJourneyRouteOutcome.InvalidEndLocation;
                }
            }

            var updateFields = new Dictionary<string, object?>
            {
                ["PlannedPath"] = JsonSerializer.Serialize(request.PlannedPath),
                ["PlannedDistanceMeters"] = request.PlannedDistanceMeters
            };

            if (request.EndLocationId.HasValue)
                updateFields["EndLocId"] = request.EndLocationId.Value;

            await _db.Query("Courier_Tours").Where("Id", request.JourneyId).UpdateAsync(updateFields, cancellationToken: cancellationToken);

            _logger.LogInformation("Journey {JourneyId} route replanned (new planned distance {Distance}m)", request.JourneyId, request.PlannedDistanceMeters);

            return ReplanJourneyRouteOutcome.Replanned;
        }
    }
}
