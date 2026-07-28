namespace CourierDTS.Dtos
{
    // POST /api/vehicles, PUT /api/vehicles/{id}
    public class VehicleRequest
    {
        public string PlateNumber { get; set; } = string.Empty;
        public string VehicleType { get; set; } = string.Empty;
        public int? CourierId { get; set; }
    }
}
