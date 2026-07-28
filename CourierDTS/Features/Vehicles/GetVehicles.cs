using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Vehicles
{
    public record GetVehiclesQuery : IRequest<IEnumerable<Vehicle>>;

    public class GetVehiclesHandler : IRequestHandler<GetVehiclesQuery, IEnumerable<Vehicle>>
    {
        private readonly QueryFactory _db;

        public GetVehiclesHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<IEnumerable<Vehicle>> Handle(GetVehiclesQuery request, CancellationToken cancellationToken)
        {
            return await _db.Query("Vehicles").GetAsync<Vehicle>(cancellationToken: cancellationToken);
        }
    }
}
