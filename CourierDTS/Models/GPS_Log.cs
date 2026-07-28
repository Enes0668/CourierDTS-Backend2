namespace CourierDTS.Models
{
    // TelemetryLogs - "POST /api/telemetry/batch" ile gelen ham GPS koordinatları.
    // long Id: her kuryeden 30 saniyede bir nokta geldiği için, diğer tablolara göre
    // çok daha hızlı büyüyecek - int'in sınırına (~2,1 milyar) takılmamak için.
    public class GPS_Log : BaseEntity<long>
    {
        public int JourneyId { get; set; }
        public Courier_Tour Journey { get; set; } = null!;

        // Bu noktayı gönderen kurye - JourneyId üzerinden Courier_Tours'a join
        // etmeden doğrudan raporlama/canlı harita sorgusu yapılabilsin diye
        // ayrıca tutuluyor.
        public int CourierId { get; set; }
        public User Courier { get; set; } = null!;

        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public DateTime Timestamp { get; set; }

        // Client'ın isFromMockProvider bayrağından geliyor - true ise bu nokta
        // sahte konum (mock GPS) uygulamasından gelmiş olabilir, sistemde şüpheli
        // olarak işaretlenir (silinmiyor, sadece işaretleniyor - denetim amaçlı).
        public bool IsSuspicious { get; set; }
    }
}
