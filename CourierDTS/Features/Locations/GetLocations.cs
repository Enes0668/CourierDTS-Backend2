using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Locations
{
    public record GetLocationsQuery : IRequest<IEnumerable<Location>>;

    public class GetLocationsHandler : IRequestHandler<GetLocationsQuery, IEnumerable<Location>>
    {
        private readonly QueryFactory _db;

        public GetLocationsHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<IEnumerable<Location>> Handle(GetLocationsQuery request, CancellationToken cancellationToken)
        {
            return await _db.Query("Locations").GetAsync<Location>(cancellationToken: cancellationToken);
        }
    }
}
