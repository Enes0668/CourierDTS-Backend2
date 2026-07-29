using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Vehicles
{
    // Kurye ana ekranı: kendine atanmış (Vehicle.CourierId = bu kurye) araçlar
    // arasından seçim yapabilmesi için - bir kurye birden fazla araca atanmış olabilir.
    public record GetMyVehiclesQuery(int CourierId) : IRequest<IEnumerable<Vehicle>>;

    public class GetMyVehiclesHandler : IRequestHandler<GetMyVehiclesQuery, IEnumerable<Vehicle>>
    {
        private readonly QueryFactory _db;

        public GetMyVehiclesHandler(QueryFactory db)
        {
            _db = db;
        }

        public async Task<IEnumerable<Vehicle>> Handle(GetMyVehiclesQuery request, CancellationToken cancellationToken)
        {
            return await _db.Query("Vehicles")
                .Where("CourierId", request.CourierId)
                .GetAsync<Vehicle>(cancellationToken: cancellationToken);
        }
    }
}
