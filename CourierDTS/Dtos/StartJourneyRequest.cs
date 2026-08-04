namespace CourierDTS.Dtos
{
    // POST /api/journeys/start - "Dağıtıma Çık" / güzergah çiz sonrası gönderilen istek.
    public class StartJourneyRequest
    {
        public int CourierId { get; set; }

        // Kuryenin sefere başlarken içinde bulunduğu kayıtlı Location - frontend
        // bunu GPS'e en yakın (5km içindeki) kayıtlı merkezden otomatik dolduruyor.
        // Eşleşen merkez yoksa null gelir (Courier_Tour.StartLocId zaten nullable).
        public int? StartLocationId { get; set; }

        // Hedef, kuryenin lokasyon listesinden seçtiği kayıtlı bir Location.
        public int EndLocationId { get; set; }

        // Kuryenin bu seferde taşıyacağı materyallerin id'leri.
        public List<int> MaterialIds { get; set; } = new();

        // Leaflet'te çizilen önerilen güzergahın koordinat dizisi (sunucu bunu
        // yeniden hesaplamıyor, sadece saklıyor). İlk nokta aynı zamanda seferin
        // başlangıç konumu - ayrıca bir StartLatitude/Longitude tutulmuyor.
        public List<PlannedPathPoint> PlannedPath { get; set; } = new();
        public double PlannedDistanceMeters { get; set; }
    }

    public class PlannedPathPoint
    {
        public double Lat { get; set; }
        public double Lng { get; set; }
    }
}
