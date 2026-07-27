using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Journeys
{
    // Admin görünümü: tüm seferleri (iş emirlerini) listeler, en yeniden eskiye.
    // CourierId verilirse sadece o kuryeye ait seferlerle sınırlanır.
    public record GetJourneysQuery(int? CourierId) : IRequest<IEnumerable<Courier_Tour>>;

    public class GetJourneysHandler : IRequestHandler<GetJourneysQuery, IEnumerable<Courier_Tour>>
    {
        private readonly QueryFactory _db;

        public GetJourneysHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<IEnumerable<Courier_Tour>> Handle(GetJourneysQuery request, CancellationToken cancellationToken)
        {
            var query = _db.Query("Courier_Tours");

            if (request.CourierId.HasValue)
                query = query.Where("CourierId", request.CourierId.Value);

            return await query.OrderByDesc("StartTime").GetAsync<Courier_Tour>(cancellationToken: cancellationToken);
        }
    }
}
