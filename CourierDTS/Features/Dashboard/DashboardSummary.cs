namespace CourierDTS.Features.Dashboard
{
    public record DashboardSummary(
        int TotalMaterialsToday,
        int InTransitCount,
        int DeliveredTodayCount,
        int DamagedOrLostTodayCount,
        IEnumerable<ActiveCourierSummary> ActiveCouriers);

    // Doluluk oranı: o kuryeye atanmış, henüz sonuçlanmamış (Delivered/Cancelled/
    // Damaged/Lost dışındaki) materyal sayısı.
    public record ActiveCourierSummary(int CourierId, string Username, string FullName, int ActiveMaterialCount);
}
