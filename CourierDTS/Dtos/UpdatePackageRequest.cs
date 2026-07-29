using System.ComponentModel.DataAnnotations;

namespace CourierDTS.Dtos
{
    // PUT /api/packages/{id}
    public class UpdatePackageRequest
    {
        [Required]
        public string Barcode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public short Priority { get; set; }
        public int PickupLocationId { get; set; }
        public int DropoffLocationId { get; set; }
    }
}
