using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Couriers
{
    // Admin görünümü: sistemdeki tüm kuryeleri (boşta olanlar dahil) listeler.
    public record GetCouriersQuery : IRequest<IEnumerable<CourierSummaryDto>>;

    public class GetCouriersHandler : IRequestHandler<GetCouriersQuery, IEnumerable<CourierSummaryDto>>
    {
        private readonly QueryFactory _db;

        public GetCouriersHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<IEnumerable<CourierSummaryDto>> Handle(GetCouriersQuery request, CancellationToken cancellationToken)
        {
            var couriers = await _db.Query("Users")
                .Where("Role", (int)UserRole.Courier)
                .GetAsync<User>(cancellationToken: cancellationToken);

            return couriers.Select(c => new CourierSummaryDto(
                c.Id,
                c.Username,
                c.FullName,
                c.Sex,
                c.DateOfBirth,
                c.Phone,
                c.IsActive,
                c.LastLat,
                c.LastLng,
                c.ActiveVehicleId));
        }
    }
}
