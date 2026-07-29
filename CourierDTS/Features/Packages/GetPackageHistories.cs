using MediatR;
using SqlKata.Execution;
using CourierDTS.Common;
using CourierDTS.Models;

namespace CourierDTS.Features.Packages
{
    // Admin görünümü: chain-of-custody geçmişi - hangi paket, ne zaman, hangi
    // eylemle güncellendi (asla silinmeyen kayıt). PackageId verilirse sadece o
    // paketin geçmişiyle sınırlanır (ör. "bu paket ne zaman PickedUp oldu" sorusu için).
    public record GetPackageHistoriesQuery(int? PackageId, int? Page, int? PageSize) : IRequest<PagedResult<Material_Log>>;

    public class GetPackageHistoriesHandler : IRequestHandler<GetPackageHistoriesQuery, PagedResult<Material_Log>>
    {
        private const int DefaultPageSize = 50;
        private const int MaxPageSize = 200;

        private readonly QueryFactory _db;

        public GetPackageHistoriesHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<PagedResult<Material_Log>> Handle(GetPackageHistoriesQuery request, CancellationToken cancellationToken)
        {
            var page = Math.Max(1, request.Page ?? 1);
            var pageSize = Math.Clamp(request.PageSize ?? DefaultPageSize, 1, MaxPageSize);

            var query = _db.Query("Material_Logs").OrderBy("ActionTime");

            if (request.PackageId.HasValue)
                query = query.Where("PackageId", request.PackageId.Value);

            var result = await query.PaginateAsync<Material_Log>(page, pageSize, cancellationToken: cancellationToken);

            return new PagedResult<Material_Log>(result.List, (int)result.Count, page, pageSize);
        }
    }
}
