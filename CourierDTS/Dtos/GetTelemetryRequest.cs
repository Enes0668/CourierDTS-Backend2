namespace CourierDTS.Dtos
{
    // POST /api/telemetry - eskiden GET ?journeyId= idi; journeyId (kuryenin GPS/konum
    // geçmişine erişen bir kimlik) URL'de/access log'larda düz metin olarak kalmasın
    // diye body'ye taşındı.
    public class GetTelemetryRequest
    {
        public int JourneyId { get; set; }
    }
}
