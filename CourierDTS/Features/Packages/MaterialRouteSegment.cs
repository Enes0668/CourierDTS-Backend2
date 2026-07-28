using CourierDTS.Models;

namespace CourierDTS.Features.Packages
{
    // "Nokta Atışı Rota İzleme": bir materyalin, kuryenin zimmetinde olduğu her
    // ayrı dönem (PickedUp -> Delivered/Cancelled/Damaged/Lost aralığı) için ayrı
    // bir segment. Aynı materyal birden fazla sefere konu olabildiğinden
    // (havuza dönüp yeniden atanabildiğinden) liste birden çok segment içerebilir.
    public record MaterialRouteSegment(
        int JourneyId,
        int CourierId,
        DateTime PickedUpAt,
        DateTime? EndedAt,
        PackageActionType? EndAction,
        IEnumerable<GPS_Log> Points);
}
