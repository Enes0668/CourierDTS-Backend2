namespace CourierDTS.Dtos
{
    // PUT /api/courier/active-vehicle
    public class SetCourierActiveVehicleRequest
    {
        public int CourierId { get; set; }
        public int VehicleId { get; set; }
    }
}
