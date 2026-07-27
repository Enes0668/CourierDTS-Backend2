using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Packages
{
    // Admin görünümü: tek bir kuryeyle sınırlı değil, tüm paketleri gösterir -
    // Delivered/Cancelled dahil, kuryenin aktif görev listesinden (mypackages) farklı.
    // AssignedCourierId: null olanlar "havuzdaki" paketleri temsil ediyor.
    public record GetAllPackagesQuery : IRequest<IEnumerable<Material>>;

    public class GetAllPackagesHandler : IRequestHandler<GetAllPackagesQuery, IEnumerable<Material>>
    {
        private readonly QueryFactory _db;

        public GetAllPackagesHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<IEnumerable<Material>> Handle(GetAllPackagesQuery request, CancellationToken cancellationToken)
        {
            return await _db.Query("Materials").GetAsync<Material>(cancellationToken: cancellationToken);
        }
    }
}
