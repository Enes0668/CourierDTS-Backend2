using MediatR;
using Npgsql;
using SqlKata.Execution;

namespace CourierDTS.Features.Vehicles
{
    public enum DeleteVehicleOutcome
    {
        NotFound,
        Deleted,
        HasRelatedRecords
    }

    public record DeleteVehicleCommand(int Id) : IRequest<DeleteVehicleOutcome>;

    public class DeleteVehicleHandler : IRequestHandler<DeleteVehicleCommand, DeleteVehicleOutcome>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<DeleteVehicleHandler> _logger;

        public DeleteVehicleHandler(QueryFactory db, ILogger<DeleteVehicleHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<DeleteVehicleOutcome> Handle(DeleteVehicleCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var affected = await _db.Query("Vehicles").Where("Id", request.Id).DeleteAsync(cancellationToken: cancellationToken);
                if (affected == 0)
                    return DeleteVehicleOutcome.NotFound;
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
            {
                // Bir kurye şu an bu aracı kullanıyorsa (ActiveVehicleId) ya da
                // geçmiş bir seferde (Courier_Tours.VehicleId) kullanılmışsa silinemez.
                return DeleteVehicleOutcome.HasRelatedRecords;
            }

            _logger.LogInformation("Vehicle {VehicleId} deleted", request.Id);

            return DeleteVehicleOutcome.Deleted;
        }
    }
}
