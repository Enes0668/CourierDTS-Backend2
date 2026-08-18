namespace CourierDTS.Models
{
    // Journeys - kuryenin "POST /api/journeys/start" ile başlattığı tek bir sefer.
    public class Courier_Tour : BaseEntity
    {
        public int CourierId { get; set; }
        public User Courier { get; set; } = null!;

        // Kuryenin o an kullandığı araç - journey başladığı anda courier'ın
        // ActiveVehicleId'sinden otomatik kopyalanır ve kalıcı kalır. Sonradan
        // kurye başka bir araca geçse bile bu journey'nin hangi araçla yapıldığı
        // bilgisi değişmez (chain-of-custody: hangi paketin hangi araçla taşındığı
        // geriye dönük bilinebilmeli). Nullable: kuryenin o an atanmış aracı
        // olmayabilir.
        public int? VehicleId { get; set; }
        public Vehicle? Vehicle { get; set; }

        // Nullable: sefer artık kuryenin canlı GPS'inden başlıyor, kayıtlı bir
        // Location'a bağlı olmak zorunda değil - StartLocId sadece "biliniyorsa
        // hangi kayıtlı noktaya yakındı" bilgisini taşıyan opsiyonel/best-effort
        // bir etiket, gerçek başlangıç konumu StartLatitude/StartLongitude'da.
        public int? StartLocId { get; set; }
        public Location? StartLocation { get; set; }

        // Kuryenin sefere başlarken bildirdiği ham GPS koordinatı - StartLocId'nin
        // 5km içinde eşleşen kayıtlı bir Location'a bağlı olmasını beklemez.
        public double? StartLatitude { get; set; }
        public double? StartLongitude { get; set; }

        public int EndLocId { get; set; }
        public Location EndLocation { get; set; } = null!;

        // Leaflet'te çizilen önerilen güzergah - koordinat dizisi JSON string
        // olarak saklanıyor (ayrı bir tabloya gerek yok, sadece görüntülemek için).
        public string? PlannedPath { get; set; }
        public double? PlannedDistanceMeters { get; set; }

        // Sefer kapandığında (Completed/Cancelled) GPS_Logs'tan hesaplanıp yazılıyor.
        public double? ActualDistanceMeters { get; set; }

        // Sadece düzgün tamamlanan (Completed) seferlerde hesaplanır - iptal
        // edilen bir seferin "planlanana göre sapması" anlamlı değil.
        public double? DistanceDeviationPercent { get; set; }

        public double? ArrivalLatitude { get; set; }
        public double? ArrivalLongitude { get; set; }

        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }

        public JourneyStatus Status { get; set; } = JourneyStatus.InProgress;

        // Kurye "Rotayı İptal Et" derken yazdığı sebep - yalnızca Cancelled seferlerde
        // dolu olur, Completed seferlerde anlamsız (bkz. CancelJourney).
        public string? CancelNotes { get; set; }
    }
}
