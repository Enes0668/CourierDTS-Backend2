using MediatR;
using SqlKata.Execution;
using CourierDTS.Common;
using CourierDTS.Models;

namespace CourierDTS.Features.Journeys
{
    // Admin görünümü: tüm seferleri (iş emirlerini) listeler, en yeniden eskiye.
    // CourierId verilirse sadece o kuryeye ait seferlerle sınırlanır, Status
    // verilirse (InProgress/Completed/Cancelled) duruma göre filtrelenir.
    public record GetJourneysQuery(int? CourierId, JourneyStatus? Status, int? Page, int? PageSize) : IRequest<PagedResult<Courier_Tour>>;

    public class GetJourneysHandler : IRequestHandler<GetJourneysQuery, PagedResult<Courier_Tour>>
    {
        private const int DefaultPageSize = 50;
        private const int MaxPageSize = 200;

        private readonly QueryFactory _db;

        public GetJourneysHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<PagedResult<Courier_Tour>> Handle(GetJourneysQuery request, CancellationToken cancellationToken)
        {
            var page = Math.Max(1, request.Page ?? 1);
            var pageSize = Math.Clamp(request.PageSize ?? DefaultPageSize, 1, MaxPageSize);

            var query = _db.Query("Courier_Tours").OrderByDesc("StartTime");

            if (request.CourierId.HasValue)
                query = query.Where("CourierId", request.CourierId.Value);

            if (request.Status.HasValue)
                query = query.Where("Status", (int)request.Status.Value);

            var result = await query.PaginateAsync<Courier_Tour>(page, pageSize, cancellationToken: cancellationToken);

            return new PagedResult<Courier_Tour>(result.List, (int)result.Count, page, pageSize);
        }
    }
}
