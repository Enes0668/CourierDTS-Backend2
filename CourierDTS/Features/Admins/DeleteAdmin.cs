using MediatR;
using Npgsql;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Admins
{
    public enum DeleteAdminOutcome
    {
        NotFound,
        Deleted,
        LastAdmin,
        HasRelatedRecords
    }

    public record DeleteAdminCommand(int Id) : IRequest<DeleteAdminOutcome>;

    public class DeleteAdminHandler : IRequestHandler<DeleteAdminCommand, DeleteAdminOutcome>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<DeleteAdminHandler> _logger;

        public DeleteAdminHandler(QueryFactory db, ILogger<DeleteAdminHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<DeleteAdminOutcome> Handle(DeleteAdminCommand request, CancellationToken cancellationToken)
        {
            var admin = await _db.Query("Users")
                .Where("Id", request.Id)
                .Where("Role", (int)UserRole.Admin)
                .FirstOrDefaultAsync<User>(cancellationToken: cancellationToken);

            if (admin == null)
                return DeleteAdminOutcome.NotFound;

            // Son admin silinirse kimse sisteme giremez, elle DB müdahalesi
            // gerekir - bu yüzden en az bir admin her zaman kalmalı.
            var adminCount = await _db.Query("Users")
                .Where("Role", (int)UserRole.Admin)
                .CountAsync<int>(cancellationToken: cancellationToken);

            if (adminCount <= 1)
                return DeleteAdminOutcome.LastAdmin;

            try
            {
                await _db.Query("Users")
                    .Where("Id", request.Id)
                    .Where("Role", (int)UserRole.Admin)
                    .DeleteAsync(cancellationToken: cancellationToken);
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
            {
                return DeleteAdminOutcome.HasRelatedRecords;
            }

            _logger.LogInformation("Admin {AdminId} deleted", request.Id);

            return DeleteAdminOutcome.Deleted;
        }
    }
}
