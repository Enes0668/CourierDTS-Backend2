using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Packages
{
    // Haritada belirli bir materyal (barkod) aratıldığında, yalnızca o materyal
    // kuryenin zimmetindeyken geçilen güzergahı döner - null: barkod bulunamadı.
    public record GetMaterialRouteQuery(string Barcode) : IRequest<IEnumerable<MaterialRouteSegment>?>;

    public class GetMaterialRouteHandler : IRequestHandler<GetMaterialRouteQuery, IEnumerable<MaterialRouteSegment>?>
    {
        private readonly QueryFactory _db;

        public GetMaterialRouteHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<IEnumerable<MaterialRouteSegment>?> Handle(GetMaterialRouteQuery request, CancellationToken cancellationToken)
        {
            var material = await _db.Query("Materials")
                .Where("Barcode", request.Barcode)
                .FirstOrDefaultAsync<Material>(cancellationToken: cancellationToken);

            if (material == null)
                return null;

            var logs = await _db.Query("Material_Logs")
                .Where("PackageId", material.Id)
                .OrderBy("ActionTime")
                .GetAsync<Material_Log>(cancellationToken: cancellationToken);

            // Zimmette geçen dönemleri (PickedUp -> sonuçlanma) çıkar.
            var segments = new List<(int JourneyId, int CourierId, DateTime PickedUpAt, DateTime? EndedAt, PackageActionType? EndAction)>();
            (int JourneyId, int CourierId, DateTime PickedUpAt)? open = null;

            foreach (var log in logs)
            {
                if (log.ActionType == PackageActionType.PickedUp)
                {
                    open = (log.JourneyId, log.CourierId, log.ActionTime);
                }
                else if (open.HasValue && log.JourneyId == open.Value.JourneyId)
                {
                    segments.Add((open.Value.JourneyId, open.Value.CourierId, open.Value.PickedUpAt, log.ActionTime, log.ActionType));
                    open = null;
                }
            }

            // Hâlâ kuryenin zimmetindeyse (henüz sonuçlanmadıysa) açık segment olarak ekle.
            if (open.HasValue)
                segments.Add((open.Value.JourneyId, open.Value.CourierId, open.Value.PickedUpAt, null, null));

            var result = new List<MaterialRouteSegment>();
            foreach (var segment in segments)
            {
                var upperBound = segment.EndedAt ?? DateTime.UtcNow;

                var points = await _db.Query("GPS_Logs")
                    .Where("JourneyId", segment.JourneyId)
                    .Where("Timestamp", ">=", segment.PickedUpAt)
                    .Where("Timestamp", "<=", upperBound)
                    .OrderBy("Timestamp")
                    .GetAsync<GPS_Log>(cancellationToken: cancellationToken);

                result.Add(new MaterialRouteSegment(segment.JourneyId, segment.CourierId, segment.PickedUpAt, segment.EndedAt, segment.EndAction, points));
            }

            return result;
        }
    }
}
