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

        // Kuryenin GPS'ten okuduğu ham başlangıç koordinatı - StartLocationId'nin
        // 5km içinde eşleşen bir Location bulamadığı durumlarda da sefer
        // başlatılabilsin diye ayrıca gönderiliyor.
        public double? StartLatitude { get; set; }
        public double? StartLongitude { get; set; }

        // Hedef, kuryenin lokasyon listesinden seçtiği kayıtlı bir Location.
        public int EndLocationId { get; set; }

        // Kuryenin bu seferde taşıyacağı materyallerin id'leri.
        public List<int> MaterialIds { get; set; } = new();

        // Leaflet'te çizilen önerilen güzergahın koordinat dizisi (sunucu bunu
        // yeniden hesaplamıyor, sadece saklıyor).
        public List<PlannedPathPoint> PlannedPath { get; set; } = new();
        public double PlannedDistanceMeters { get; set; }
    }

    public class PlannedPathPoint
    {
        public double Lat { get; set; }
        public double Lng { get; set; }
    }
}
