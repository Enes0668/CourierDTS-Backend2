using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Telemetry
{
    // Admin görünümü: bir seferin GPS geçmişini, zaman sırasına göre döner
    // (haritada rota çizmek için).
    public record GetTelemetryQuery(int JourneyId) : IRequest<IEnumerable<GPS_Log>>;

    public class GetTelemetryHandler : IRequestHandler<GetTelemetryQuery, IEnumerable<GPS_Log>>
    {
        private readonly QueryFactory _db;

        public GetTelemetryHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<IEnumerable<GPS_Log>> Handle(GetTelemetryQuery request, CancellationToken cancellationToken)
        {
            return await _db.Query("GPS_Logs")
                .Where("JourneyId", request.JourneyId)
                .OrderBy("Timestamp")
                .GetAsync<GPS_Log>(cancellationToken: cancellationToken);
        }
    }
}
