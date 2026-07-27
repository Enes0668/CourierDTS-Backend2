using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Locations
{
    public record UpdateLocationCommand(
        int Id,
        string Name,
        string Address,
        double Latitude,
        double Longitude,
        string ContactPerson,
        string ContactPhone) : IRequest<Location?>;

    public class UpdateLocationHandler : IRequestHandler<UpdateLocationCommand, Location?>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<UpdateLocationHandler> _logger;

        public UpdateLocationHandler(QueryFactory db, ILogger<UpdateLocationHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<Location?> Handle(UpdateLocationCommand request, CancellationToken cancellationToken)
        {
            var affected = await _db.Query("Locations").Where("Id", request.Id).UpdateAsync(new
            {
                request.Name,
                request.Address,
                request.Latitude,
                request.Longitude,
                request.ContactPerson,
                request.ContactPhone
            }, cancellationToken: cancellationToken);

            if (affected == 0)
                return null;

            var location = await _db.Query("Locations").Where("Id", request.Id).FirstOrDefaultAsync<Location>(cancellationToken: cancellationToken);

            _logger.LogInformation("Location {LocationId} updated", request.Id);

            return location;
        }
    }
}
