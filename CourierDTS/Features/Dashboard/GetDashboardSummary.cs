using MediatR;
using SqlKata.Execution;
using CourierDTS.Common;
using CourierDTS.Models;

namespace CourierDTS.Features.Dashboard
{
    // 5.1 Dashboard ve Canlı Takip - "Anlık Durum" ve "Aktif Kuryeler" özeti.
    public record GetDashboardSummaryQuery : IRequest<DashboardSummary>;

    public class GetDashboardSummaryHandler : IRequestHandler<GetDashboardSummaryQuery, DashboardSummary>
    {
        private readonly QueryFactory _db;

        public GetDashboardSummaryHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<DashboardSummary> Handle(GetDashboardSummaryQuery request, CancellationToken cancellationToken)
        {
            // "Bugün" Türkiye takvim gününe göre hesaplanıyor. Materials.CreatedAt artık
            // Türkiye saati olarak yazılıyor (TurkeyTime.Now, bkz. CreatePackage.cs), bu
            // yüzden o sütuna karşı Türkiye gün sınırı doğrudan kullanılıyor. Material_Logs.ActionTime
            // ise mobil cihazdan geldiği gibi gerçek UTC olarak saklanıyor - aynı Türkiye
            // takvim gününü ifade eden sınırın gerçek UTC karşılığına çevrilmesi gerekiyor
            // (Türkiye UTC+3, DST uygulamıyor).
            var turkeyToday = TurkeyTime.Now.Date;
            var turkeyTomorrow = turkeyToday.AddDays(1);
            var actionTimeTodayStart = turkeyToday.AddHours(-3);
            var actionTimeTomorrowStart = turkeyTomorrow.AddHours(-3);

            var totalToday = (await _db.Query("Materials")
                .Where("CreatedAt", ">=", turkeyToday)
                .Where("CreatedAt", "<", turkeyTomorrow)
                .GetAsync<Material>(cancellationToken: cancellationToken)).Count();

            var inTransit = (await _db.Query("Materials")
                .WhereIn("Status", new[] { (int)PackageStatus.PickedUp, (int)PackageStatus.InTransit })
                .GetAsync<Material>(cancellationToken: cancellationToken)).Count();

            var deliveredToday = (await _db.Query("Material_Logs")
                .Where("ActionType", (int)PackageActionType.Delivered)
                .Where("ActionTime", ">=", actionTimeTodayStart)
                .Where("ActionTime", "<", actionTimeTomorrowStart)
                .GetAsync<Material_Log>(cancellationToken: cancellationToken))
                .Select(l => l.PackageId).Distinct().Count();

            var damagedOrLostToday = (await _db.Query("Material_Logs")
                .WhereIn("ActionType", new[] { (int)PackageActionType.Damaged, (int)PackageActionType.Lost })
                .Where("ActionTime", ">=", actionTimeTodayStart)
                .Where("ActionTime", "<", actionTimeTomorrowStart)
                .GetAsync<Material_Log>(cancellationToken: cancellationToken))
                .Select(l => l.PackageId).Distinct().Count();

            var activeCouriers = await _db.Query("Users")
                .Where("Role", (int)UserRole.Courier)
                .Where("IsActive", true)
                .GetAsync<User>(cancellationToken: cancellationToken);

            var activeCourierIds = activeCouriers.Select(c => c.Id).ToList();

            var activeMaterialsByCourier = activeCourierIds.Count == 0
                ? new List<Material>()
                : (await _db.Query("Materials")
                    .WhereIn("AssignedCourierId", activeCourierIds)
                    .Where("Status", "<>", (int)PackageStatus.Delivered)
                    .Where("Status", "<>", (int)PackageStatus.Cancelled)
                    .Where("Status", "<>", (int)PackageStatus.Damaged)
                    .Where("Status", "<>", (int)PackageStatus.Lost)
                    .GetAsync<Material>(cancellationToken: cancellationToken)).ToList();

            var activeCourierSummaries = activeCouriers.Select(c => new ActiveCourierSummary(
                c.Id,
                c.Username,
                c.FullName,
                activeMaterialsByCourier.Count(m => m.AssignedCourierId == c.Id)));

            return new DashboardSummary(totalToday, inTransit, deliveredToday, damagedOrLostToday, activeCourierSummaries);
        }
    }
}
