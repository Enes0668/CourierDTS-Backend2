using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Vehicles
{
    public enum SetCourierActiveVehicleOutcome
    {
        CourierNotFound,
        VehicleNotAssignedToCourier,
        Success
    }

    // Kurye, kendine atanmış araçlardan birini "şu an kullandığım araç" olarak
    // seçer. Sadece Vehicle.CourierId = bu kurye olan araçlar seçilebilir -
    // başka bir kuryenin aracı seçilemez (sunucu tarafında doğrulanıyor).
    public record SetCourierActiveVehicleCommand(int CourierId, int VehicleId) : IRequest<SetCourierActiveVehicleOutcome>;

    public class SetCourierActiveVehicleHandler : IRequestHandler<SetCourierActiveVehicleCommand, SetCourierActiveVehicleOutcome>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<SetCourierActiveVehicleHandler> _logger;

        public SetCourierActiveVehicleHandler(QueryFactory db, ILogger<SetCourierActiveVehicleHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<SetCourierActiveVehicleOutcome> Handle(SetCourierActiveVehicleCommand request, CancellationToken cancellationToken)
        {
            var courierExists = await _db.Query("Users")
                .Where("Id", request.CourierId)
                .Where("Role", (int)UserRole.Courier)
                .FirstOrDefaultAsync<User>(cancellationToken: cancellationToken) != null;

            if (!courierExists)
                return SetCourierActiveVehicleOutcome.CourierNotFound;

            var vehicleBelongsToCourier = await _db.Query("Vehicles")
                .Where("Id", request.VehicleId)
                .Where("CourierId", request.CourierId)
                .FirstOrDefaultAsync<Vehicle>(cancellationToken: cancellationToken) != null;

            if (!vehicleBelongsToCourier)
                return SetCourierActiveVehicleOutcome.VehicleNotAssignedToCourier;

            await _db.Query("Users").Where("Id", request.CourierId).UpdateAsync(new
            {
                ActiveVehicleId = request.VehicleId
            }, cancellationToken: cancellationToken);

            _logger.LogInformation("Courier {CourierId} switched active vehicle to {VehicleId}", request.CourierId, request.VehicleId);

            return SetCourierActiveVehicleOutcome.Success;
        }
    }
}
