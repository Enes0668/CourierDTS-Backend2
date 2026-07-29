using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Packages
{
    // Kurye ana ekranı: hem kendine atanmış hem de henüz kimseye atanmamış
    // (havuzdaki, AssignedCourierId: null - herkesin alabileceği) materyalleri
    // birlikte döner.
    public record GetMyPackagesQuery(int CourierId) : IRequest<IEnumerable<Material>>;

    public class GetMyPackagesHandler : IRequestHandler<GetMyPackagesQuery, IEnumerable<Material>>
    {
        private readonly QueryFactory _db;

        public GetMyPackagesHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<IEnumerable<Material>> Handle(GetMyPackagesQuery request, CancellationToken cancellationToken)
        {
            return await _db.Query("Materials")
                .Where(q => q.Where("AssignedCourierId", request.CourierId).OrWhereNull("AssignedCourierId"))
                .Where("Status", "<>", (int)PackageStatus.Delivered)
                .Where("Status", "<>", (int)PackageStatus.Cancelled)
                .Where("Status", "<>", (int)PackageStatus.Damaged)
                .Where("Status", "<>", (int)PackageStatus.Lost)
                .GetAsync<Material>(cancellationToken: cancellationToken);
        }
    }
}
