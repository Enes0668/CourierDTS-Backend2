using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Common
{
    public record JourneyRouteSummary(double? ActualDistanceMeters, double? LastLatitude, double? LastLongitude);

    // Sefer kapanışında (Completed/Cancelled) GPS_Logs'tan kullanılan yolun
    // uzunluğunu ve son (varış) noktasını hesaplayan ortak yardımcı -
    // CompleteJourney ve CancelJourney ikisi de kullanıyor.
    public static class JourneyDistanceCalculator
    {
        public static async Task<JourneyRouteSummary> ComputeAsync(QueryFactory db, int journeyId, CancellationToken cancellationToken)
        {
            var points = (await db.Query("GPS_Logs")
                .Where("JourneyId", journeyId)
                .OrderBy("Timestamp")
                .GetAsync<GPS_Log>(cancellationToken: cancellationToken)).ToList();

            if (points.Count == 0)
                return new JourneyRouteSummary(null, null, null);

            double total = 0;
            for (var i = 1; i < points.Count; i++)
            {
                total += GeoDistance.Meters(
                    points[i - 1].Latitude, points[i - 1].Longitude,
                    points[i].Latitude, points[i].Longitude);
            }

            var last = points[^1];
            return new JourneyRouteSummary(total, last.Latitude, last.Longitude);
        }
    }
}
