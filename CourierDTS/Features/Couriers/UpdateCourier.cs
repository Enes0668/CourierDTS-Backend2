using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Couriers
{
    public record UpdateCourierCommand(
        int Id,
        string Username,
        string FullName,
        char? Sex,
        DateOnly DateOfBirth,
        string Phone,
        int? ActiveVehicleId) : IRequest<CourierSummaryDto?>;

    public class UpdateCourierHandler : IRequestHandler<UpdateCourierCommand, CourierSummaryDto?>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<UpdateCourierHandler> _logger;

        public UpdateCourierHandler(QueryFactory db, ILogger<UpdateCourierHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<CourierSummaryDto?> Handle(UpdateCourierCommand request, CancellationToken cancellationToken)
        {
            var affected = await _db.Query("Users")
                .Where("Id", request.Id)
                .Where("Role", (int)UserRole.Courier)
                .UpdateAsync(new
                {
                    request.Username,
                    request.FullName,
                    request.Sex,
                    request.DateOfBirth,
                    request.Phone,
                    request.ActiveVehicleId
                }, cancellationToken: cancellationToken);

            if (affected == 0)
                return null;

            var courier = await _db.Query("Users").Where("Id", request.Id).FirstOrDefaultAsync<User>(cancellationToken: cancellationToken);

            _logger.LogInformation("Courier {CourierId} updated", request.Id);

            return new CourierSummaryDto(
                courier!.Id,
                courier.Username,
                courier.FullName,
                courier.Sex,
                courier.DateOfBirth,
                courier.Phone,
                courier.IsActive,
                courier.LastLat,
                courier.LastLng,
                courier.ActiveVehicleId);
        }
    }
}
