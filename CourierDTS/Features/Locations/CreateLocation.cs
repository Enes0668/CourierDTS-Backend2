using MediatR;
using SqlKata.Execution;
using CourierDTS.Common;
using CourierDTS.Models;

namespace CourierDTS.Features.Locations
{
    public record CreateLocationCommand(
        string Name,
        string Address,
        double Latitude,
        double Longitude,
        string ContactPerson,
        string ContactPhone) : IRequest<Location>;

    public class CreateLocationHandler : IRequestHandler<CreateLocationCommand, Location>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<CreateLocationHandler> _logger;

        public CreateLocationHandler(QueryFactory db, ILogger<CreateLocationHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<Location> Handle(CreateLocationCommand request, CancellationToken cancellationToken)
        {
            var createdAt = TurkeyTime.Now;

            var newId = await _db.Query("Locations").InsertGetIdAsync<int>(new
            {
                request.Name,
                request.Address,
                request.Latitude,
                request.Longitude,
                request.ContactPerson,
                request.ContactPhone,
                CreatedAt = createdAt
            }, cancellationToken: cancellationToken);

            var location = new Location
            {
                Id = newId,
                Name = request.Name,
                Address = request.Address,
                Latitude = request.Latitude,
                Longitude = request.Longitude,
                ContactPerson = request.ContactPerson,
                ContactPhone = request.ContactPhone,
                CreatedAt = createdAt
            };

            _logger.LogInformation("Location {LocationId} created ({Name})", location.Id, location.Name);

            return location;
        }
    }
}
