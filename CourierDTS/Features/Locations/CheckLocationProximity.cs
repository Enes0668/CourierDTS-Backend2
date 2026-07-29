using MediatR;
using SqlKata.Execution;
using CourierDTS.Common;
using CourierDTS.Models;

namespace CourierDTS.Features.Locations
{
    public record CheckLocationProximityResult(bool Found, bool WithinRange, double? DistanceMeters);

    // "Etkileşime geç" butonu: kurye bir lokasyon seçip kendi GPS'ini gönderir,
    // sunucu bu ikisi arası mesafeyi hesaplar. 100m'nin dışındaysa paket al/bırak
    // sekmesi açılmamalı - tüm doğrulama sunucuda, mobil cihaza güvenilmiyor.
    public record CheckLocationProximityQuery(int LocationId, double Latitude, double Longitude) : IRequest<CheckLocationProximityResult>;

    public class CheckLocationProximityHandler : IRequestHandler<CheckLocationProximityQuery, CheckLocationProximityResult>
    {
        public const double ProximityThresholdMeters = 100;

        private readonly QueryFactory _db;

        public CheckLocationProximityHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<CheckLocationProximityResult> Handle(CheckLocationProximityQuery request, CancellationToken cancellationToken)
        {
            var location = await _db.Query("Locations").Where("Id", request.LocationId).FirstOrDefaultAsync<Location>(cancellationToken: cancellationToken);
            if (location == null)
                return new CheckLocationProximityResult(false, false, null);

            var distance = GeoDistance.Meters(location.Latitude, location.Longitude, request.Latitude, request.Longitude);

            return new CheckLocationProximityResult(true, distance <= ProximityThresholdMeters, distance);
        }
    }
}
