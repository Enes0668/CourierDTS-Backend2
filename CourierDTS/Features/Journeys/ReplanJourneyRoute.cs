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
        Replanned
    }

    // Kurye planlanan rotadan sapıp farklı bir yol tercih ettiğinde çağrılır -
    // frontend'in yeniden çizdiği güzergah, seferin GÜNCEL planı olarak üzerine
    // yazılır. Bu birden fazla kez tekrarlanabilir (her sapmada yeniden). Not:
    // PlannedDistanceMeters her seferinde güncellendiği için, sefer sonundaki
    // sapma yüzdesi (DistanceDeviationPercent) her zaman EN SON kabul edilen
    // plana göre hesaplanır, seferin en başındaki ilk plana göre değil.
    public record ReplanJourneyRouteCommand(int JourneyId, List<PlannedPathPoint> PlannedPath, double PlannedDistanceMeters) : IRequest<ReplanJourneyRouteOutcome>;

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

            await _db.Query("Courier_Tours").Where("Id", request.JourneyId).UpdateAsync(new
            {
                PlannedPath = JsonSerializer.Serialize(request.PlannedPath),
                request.PlannedDistanceMeters
            }, cancellationToken: cancellationToken);

            _logger.LogInformation("Journey {JourneyId} route replanned (new planned distance {Distance}m)", request.JourneyId, request.PlannedDistanceMeters);

            return ReplanJourneyRouteOutcome.Replanned;
        }
    }
}
