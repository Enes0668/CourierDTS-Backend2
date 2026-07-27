using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Packages
{
    // Admin görünümü: chain-of-custody geçmişi - hangi paket, ne zaman, hangi
    // eylemle güncellendi (asla silinmeyen kayıt). PackageId verilirse sadece o
    // paketin geçmişiyle sınırlanır (ör. "bu paket ne zaman PickedUp oldu" sorusu için).
    public record GetPackageHistoriesQuery(int? PackageId) : IRequest<IEnumerable<Material_Log>>;

    public class GetPackageHistoriesHandler : IRequestHandler<GetPackageHistoriesQuery, IEnumerable<Material_Log>>
    {
        private readonly QueryFactory _db;

        public GetPackageHistoriesHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<IEnumerable<Material_Log>> Handle(GetPackageHistoriesQuery request, CancellationToken cancellationToken)
        {
            var query = _db.Query("Material_Logs");

            if (request.PackageId.HasValue)
                query = query.Where("PackageId", request.PackageId.Value);

            return await query.OrderBy("ActionTime").GetAsync<Material_Log>(cancellationToken: cancellationToken);
        }
    }
}
