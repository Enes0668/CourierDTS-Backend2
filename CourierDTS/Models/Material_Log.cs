namespace CourierDTS.Models
{
    // PackageHistories - "POST /api/packages/sync-actions" ile gelen her eylemin kaydı.
    // KRİTİK KURAL: bu tablodan hiçbir satır silinmemeli (soft-delete bile yapılmamalı) -
    // paketin hareketi kanunlar gereği kalıcı loglanmak zorunda (Chain of Custody).
    public class Material_Log : BaseEntity
    {
        public int JourneyId { get; set; }
        public Courier_Tour Journey { get; set; } = null!;

        public int PackageId { get; set; }
        public Material Package { get; set; } = null!;

        // Bu eylemi fiilen yapan kurye - JourneyId üzerinden Courier_Tours'a
        // join etmeden doğrudan raporlama yapılabilsin diye ayrıca tutuluyor.
        public int CourierId { get; set; }
        public User Courier { get; set; } = null!;

        // Bu eylemin fiilen hangi lokasyonda yapıldığı (ör. kurye kartı okuttuğu
        // hastanenin/deponun Id'si) - "Bu materyal bu hastaneye mi ait?" doğrulaması
        // (Merkezi Doğrulama) bu alan ile Package.PickupLocId/DropoffLocId'nin
        // sunucu tarafında karşılaştırılmasıyla yapılıyor (bkz. SyncActionsHandler).
        // Nullable: bu alan eklenmeden önce oluşmuş eski kayıtlarda yok.
        public int? LocationId { get; set; }
        public Location? Location { get; set; }

        public PackageActionType ActionType { get; set; }
        public DateTime ActionTime { get; set; }
        public string? Notes { get; set; }
    }
}
