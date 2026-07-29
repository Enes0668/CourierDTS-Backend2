using System.ComponentModel.DataAnnotations;

namespace CourierDTS.Dtos
{
    // POST /api/packages
    public class CreatePackageRequest
    {
        [Required]
        public string Barcode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public short Priority { get; set; }
        public int PickupLocationId { get; set; }
        public int DropoffLocationId { get; set; }
        // Kurye ataması burada yapılmıyor - paket önce havuza düşüyor,
        // atama ayrı bir işlem (PUT /api/packages/{id}/assign).
    }
}
