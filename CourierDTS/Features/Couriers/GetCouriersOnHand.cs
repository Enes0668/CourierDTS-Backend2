using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Couriers
{
    public record CourierOnHandDto(int CourierId, string Username, string FullName, IEnumerable<Material> Packages);

    // Admin görünümü: "kimin elinde ne var" - courierId verilmezse sadece aktif
    // (IsActive: true) kuryeleri, verilirse (aktif olsun olmasın) o tek kuryeyi
    // döner. Her kurye için, üzerine atanmış ve fiilen elinde olan (PickedUp/
    // InTransit - henüz almadığı Pending ya da sonuçlanmış paketler hariç)
    // materyaller listelenir.
    public record GetCouriersOnHandQuery(int? CourierId) : IRequest<IEnumerable<CourierOnHandDto>>;

    public class GetCouriersOnHandHandler : IRequestHandler<GetCouriersOnHandQuery, IEnumerable<CourierOnHandDto>>
    {
        private readonly QueryFactory _db;

        public GetCouriersOnHandHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<IEnumerable<CourierOnHandDto>> Handle(GetCouriersOnHandQuery request, CancellationToken cancellationToken)
        {
            var courierQuery = _db.Query("Users").Where("Role", (int)UserRole.Courier);

            courierQuery = request.CourierId.HasValue
                ? courierQuery.Where("Id", request.CourierId.Value)
                : courierQuery.Where("IsActive", true);

            var couriers = (await courierQuery.GetAsync<User>(cancellationToken: cancellationToken)).ToList();
            if (couriers.Count == 0)
                return Enumerable.Empty<CourierOnHandDto>();

            var courierIds = couriers.Select(c => c.Id).ToList();

            var packages = await _db.Query("Materials")
                .WhereIn("AssignedCourierId", courierIds)
                .WhereIn("Status", new[] { (int)PackageStatus.PickedUp, (int)PackageStatus.InTransit })
                .GetAsync<Material>(cancellationToken: cancellationToken);

            var packagesByCourier = packages.ToLookup(m => m.AssignedCourierId!.Value);

            return couriers
                .Select(c => new CourierOnHandDto(c.Id, c.Username, c.FullName, packagesByCourier[c.Id]))
                .ToList();
        }
    }
}
