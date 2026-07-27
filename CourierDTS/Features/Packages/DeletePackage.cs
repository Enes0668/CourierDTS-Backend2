using MediatR;
using Npgsql;
using SqlKata.Execution;

namespace CourierDTS.Features.Packages
{
    public enum DeletePackageOutcome
    {
        NotFound,
        Deleted,
        HasRelatedRecords
    }

    public record DeletePackageCommand(int Id) : IRequest<DeletePackageOutcome>;

    public class DeletePackageHandler : IRequestHandler<DeletePackageCommand, DeletePackageOutcome>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<DeletePackageHandler> _logger;

        public DeletePackageHandler(QueryFactory db, ILogger<DeletePackageHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<DeletePackageOutcome> Handle(DeletePackageCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var affected = await _db.Query("Materials").Where("Id", request.Id).DeleteAsync(cancellationToken: cancellationToken);
                if (affected == 0)
                    return DeletePackageOutcome.NotFound;
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
            {
                // PackageHistories -> Package FK'si Restrict, yani geçmişi olan bir
                // paket silinemiyor (chain-of-custody).
                return DeletePackageOutcome.HasRelatedRecords;
            }

            _logger.LogInformation("Package {PackageId} deleted", request.Id);

            return DeletePackageOutcome.Deleted;
        }
    }
}
