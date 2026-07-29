using CourierDTS.Models;

namespace CourierDTS.Dtos
{
    // POST /api/packages/sync-actions
    public class SyncActionsRequest
    {
        public int CourierId { get; set; }
        public int JourneyId { get; set; }
        public List<SyncActionItem> Actions { get; set; } = new();
    }

    public class SyncActionItem
    {
        public int PackageId { get; set; }

        // Bu eylemin fiilen yapıldığı lokasyon (ör. hastanenin/deponun kendi
        // QR/barkodu okutularak elde edilir) - Merkezi Doğrulama (API Validation)
        // için sunucu bunu Package.PickupLocId/DropoffLocId ile karşılaştırır.
        public int LocationId { get; set; }

        // Kuryenin eylem anındaki gerçek GPS konumu - sunucu bunu LocationId'nin
        // kayıtlı koordinatıyla karşılaştırıp 100m içinde mi diye tekrar doğrular
        // (checkin endpoint'i sadece ekranı açmadan önceki ön kontrol, buradaki asıl
        // işlem sırasında tekrar kontrol edilmeden mobil cihaza güvenilmemeli).
        public double Latitude { get; set; }
        public double Longitude { get; set; }

        public PackageActionType ActionType { get; set; }
        public DateTime ActionTime { get; set; }
        public string? Notes { get; set; }
    }
}
