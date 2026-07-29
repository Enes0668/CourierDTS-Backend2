using MediatR;
using SqlKata.Execution;
using CourierDTS.Common;
using CourierDTS.Models;

namespace CourierDTS.Features.Packages
{
    // Admin görünümü: tek bir kuryeyle sınırlı değil, tüm paketleri gösterir -
    // Delivered/Cancelled dahil, kuryenin aktif görev listesinden (mypackages) farklı.
    // AssignedCourierId: null olanlar "havuzdaki" paketleri temsil ediyor.
    // Status/CourierId opsiyonel filtre; veri büyüdükçe tüm tabloyu tek seferde
    // dönmemek için sayfalanmış sonuç veriyor.
    public record GetAllPackagesQuery(PackageStatus? Status, int? CourierId, int? Page, int? PageSize) : IRequest<PagedResult<Material>>;

    public class GetAllPackagesHandler : IRequestHandler<GetAllPackagesQuery, PagedResult<Material>>
    {
        private const int DefaultPageSize = 50;
        private const int MaxPageSize = 200;

        private readonly QueryFactory _db;

        public GetAllPackagesHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<PagedResult<Material>> Handle(GetAllPackagesQuery request, CancellationToken cancellationToken)
        {
            var page = Math.Max(1, request.Page ?? 1);
            var pageSize = Math.Clamp(request.PageSize ?? DefaultPageSize, 1, MaxPageSize);

            var query = _db.Query("Materials").OrderByDesc("CreatedAt");

            if (request.Status.HasValue)
                query = query.Where("Status", (int)request.Status.Value);

            if (request.CourierId.HasValue)
                query = query.Where("AssignedCourierId", request.CourierId.Value);

            var result = await query.PaginateAsync<Material>(page, pageSize, cancellationToken: cancellationToken);

            return new PagedResult<Material>(result.List, (int)result.Count, page, pageSize);
        }
    }
}
