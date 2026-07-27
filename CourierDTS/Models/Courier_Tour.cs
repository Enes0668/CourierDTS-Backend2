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

        public int StartLocId { get; set; }
        public Location StartLocation { get; set; } = null!;

        public int EndLocId { get; set; }
        public Location EndLocation { get; set; } = null!;

        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }

        public JourneyStatus Status { get; set; } = JourneyStatus.InProgress;
    }
}
