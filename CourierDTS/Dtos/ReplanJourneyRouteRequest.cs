namespace CourierDTS.Dtos
{
    // PUT /api/journeys/{id}/replan - kurye planlanan rotadan sapıp yeni bir yol
    // seçtiğinde, frontend'in yeniden çizdiği güzergah buradan gönderilir.
    public class ReplanJourneyRouteRequest
    {
        public List<PlannedPathPoint> PlannedPath { get; set; } = new();
        public double PlannedDistanceMeters { get; set; }

        // Opsiyonel: kurye günün sonraki durağına geçtiğinde (yeni bir Location'a
        // yöneldiğinde) gönderilir - verilirse Courier_Tour.EndLocId bu değerle
        // güncellenir. Gönderilmezse (null) mevcut EndLocId'ye dokunulmaz.
        public int? EndLocationId { get; set; }
    }
}
