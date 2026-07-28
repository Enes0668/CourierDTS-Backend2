using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Vehicles
{
    public record UpdateVehicleCommand(int Id, string PlateNumber, string VehicleType, int? CourierId) : IRequest<Vehicle?>;

    public class UpdateVehicleHandler : IRequestHandler<UpdateVehicleCommand, Vehicle?>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<UpdateVehicleHandler> _logger;

        public UpdateVehicleHandler(QueryFactory db, ILogger<UpdateVehicleHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<Vehicle?> Handle(UpdateVehicleCommand request, CancellationToken cancellationToken)
        {
            var affected = await _db.Query("Vehicles").Where("Id", request.Id).UpdateAsync(new
            {
                request.PlateNumber,
                request.VehicleType,
                request.CourierId
            }, cancellationToken: cancellationToken);

            if (affected == 0)
                return null;

            var vehicle = await _db.Query("Vehicles").Where("Id", request.Id).FirstOrDefaultAsync<Vehicle>(cancellationToken: cancellationToken);

            _logger.LogInformation("Vehicle {VehicleId} updated", request.Id);

            return vehicle;
        }
    }
}
