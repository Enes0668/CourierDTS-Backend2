namespace CourierDTS.Models
{
    // Packages - "POST /api/packages" ile yönetici tarafından oluşturulan tıbbi numune/paket.
    public class Material : BaseEntity
    {
        // Sahada barkod okutularak tanımlandığı için zorunlu - barkodsuz materyal
        // fiziksel akışta tanımlanamaz.
        public string Barcode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public short Priority { get; set; }

        public int PickupLocId { get; set; }
        public Location PickupLocation { get; set; } = null!;

        public int DropoffLocId { get; set; }
        public Location DropoffLocation { get; set; } = null!;

        // Nullable: paket henüz bir kuryeye atanmadan da oluşturulabilir.
        public int? AssignedCourierId { get; set; }
        public User? AssignedCourier { get; set; }

        // Nullable: paket henüz hiçbir seferde taşınmadıysa null. Bir Journey birden
        // çok Package taşıyabilir (courier aynı seferde birden fazla paket götürebilir);
        // bu alan paketin şu anki/son ait olduğu seferi tutar (SyncActions ile güncellenir).
        public int? JourneyId { get; set; }
        public Courier_Tour? Journey { get; set; }

        public PackageStatus Status { get; set; } = PackageStatus.Pending;

        // Paket ne zaman oluşturuldu (Pending'e ilk düştüğü an). Sonraki durum
        // değişikliklerinin (PickedUp/InTransit/Delivered/Cancelled) tarihi zaten
        // PackageHistories.ActionTime üzerinden tutuluyor - bu alan sadece o
        // tabloda hiç kaydı olmayan ilk anı (oluşturulma) kapatıyor.
        public DateTime CreatedAt { get; set; }

        public void Cancel()
        {
            if (Status == PackageStatus.Delivered)
                throw new InvalidOperationException("Teslim edilmiş bir paket iptal edilemez.");

            Status = PackageStatus.Cancelled;
        }
    }
}
