namespace CourierDTS.Dtos
{
    // POST /api/locations/{id}/checkin - "etkileşime geç" butonuna basılınca,
    // paket al/bırak sekmesini açmadan önceki yakınlık doğrulaması.
    public class LocationCheckInRequest
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
    }
}
