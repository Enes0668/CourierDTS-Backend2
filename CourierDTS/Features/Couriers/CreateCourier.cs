using MediatR;
using SqlKata.Execution;
using CourierDTS.Auth;
using CourierDTS.Common;
using CourierDTS.Models;

namespace CourierDTS.Features.Couriers
{
    public record CreateCourierCommand(
        string Username,
        string FullName,
        char? Sex,
        DateOnly DateOfBirth,
        string Phone,
        int? ActiveVehicleId,
        string Password) : IRequest<CourierSummaryDto>;

    public class CreateCourierHandler : IRequestHandler<CreateCourierCommand, CourierSummaryDto>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<CreateCourierHandler> _logger;

        public CreateCourierHandler(QueryFactory db, ILogger<CreateCourierHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<CourierSummaryDto> Handle(CreateCourierCommand request, CancellationToken cancellationToken)
        {
            var passwordHash = PasswordHasher.Hash(request.Password);

            var newId = await _db.Query("Users").InsertGetIdAsync<int>(new
            {
                Role = (int)UserRole.Courier,
                request.Username,
                request.FullName,
                request.Sex,
                request.DateOfBirth,
                request.Phone,
                request.ActiveVehicleId,
                IsActive = false,
                PasswordHash = passwordHash,
                CreatedAt = TurkeyTime.Now
            }, cancellationToken: cancellationToken);

            _logger.LogInformation("Courier {CourierId} created ({Username} - {FullName})", newId, request.Username, request.FullName);

            return new CourierSummaryDto(
                newId,
                request.Username,
                request.FullName,
                request.Sex,
                request.DateOfBirth,
                request.Phone,
                IsActive: false,
                LastLat: null,
                LastLng: null,
                request.ActiveVehicleId);
        }
    }
}
