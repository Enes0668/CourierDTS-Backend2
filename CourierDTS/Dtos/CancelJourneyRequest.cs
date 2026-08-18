namespace CourierDTS.Dtos
{
    // PUT /api/journeys/{id}/cancel - "Rotayı İptal Et" onayından sonra kuryenin
    // yazdığı sebep (opsiyonel). Eskiden bu endpoint hiç body almıyordu, kurye
    // notu backend'e hiç ulaşmıyordu.
    public class CancelJourneyRequest
    {
        public string? Notes { get; set; }
    }
}
