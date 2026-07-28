namespace CourierDTS.Dtos
{
    // PUT /api/couriers/{fromCourierId}/transfer
    public class TransferCourierMaterialsRequest
    {
        public int ToCourierId { get; set; }
    }
}
