using MediatR;
using Npgsql;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Couriers
{
    public enum DeleteCourierOutcome
    {
        NotFound,
        Deleted,
        HasRelatedRecords
    }

    public record DeleteCourierCommand(int Id) : IRequest<DeleteCourierOutcome>;

    public class DeleteCourierHandler : IRequestHandler<DeleteCourierCommand, DeleteCourierOutcome>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<DeleteCourierHandler> _logger;

        public DeleteCourierHandler(QueryFactory db, ILogger<DeleteCourierHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<DeleteCourierOutcome> Handle(DeleteCourierCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var affected = await _db.Query("Users")
                    .Where("Id", request.Id)
                    .Where("Role", (int)UserRole.Courier)
                    .DeleteAsync(cancellationToken: cancellationToken);

                if (affected == 0)
                    return DeleteCourierOutcome.NotFound;
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
            {
                // İlişkili kayıtları varsa (paket, sefer geçmişi vb.) silme reddedilir.
                return DeleteCourierOutcome.HasRelatedRecords;
            }

            _logger.LogInformation("Courier {CourierId} deleted", request.Id);

            return DeleteCourierOutcome.Deleted;
        }
    }
}
