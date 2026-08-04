using MediatR;
using SqlKata.Execution;
using CourierDTS.Common;
using CourierDTS.Models;

namespace CourierDTS.Features.Vehicles
{
    public record CreateVehicleCommand(string PlateNumber, string VehicleType, int? CourierId) : IRequest<Vehicle>;

    public class CreateVehicleHandler : IRequestHandler<CreateVehicleCommand, Vehicle>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<CreateVehicleHandler> _logger;

        public CreateVehicleHandler(QueryFactory db, ILogger<CreateVehicleHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<Vehicle> Handle(CreateVehicleCommand request, CancellationToken cancellationToken)
        {
            var createdAt = TurkeyTime.Now;

            var newId = await _db.Query("Vehicles").InsertGetIdAsync<int>(new
            {
                request.PlateNumber,
                request.VehicleType,
                request.CourierId,
                CreatedAt = createdAt
            }, cancellationToken: cancellationToken);

            var vehicle = new Vehicle
            {
                Id = newId,
                PlateNumber = request.PlateNumber,
                VehicleType = request.VehicleType,
                CourierId = request.CourierId,
                CreatedAt = createdAt
            };

            _logger.LogInformation("Vehicle {VehicleId} created ({PlateNumber})", vehicle.Id, vehicle.PlateNumber);

            return vehicle;
        }
    }
}
