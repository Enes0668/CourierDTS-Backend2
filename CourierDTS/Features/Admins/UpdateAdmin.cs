using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Admins
{
    public record UpdateAdminCommand(int Id, string Username, string FullName, string Phone) : IRequest<AdminSummaryDto?>;

    public class UpdateAdminHandler : IRequestHandler<UpdateAdminCommand, AdminSummaryDto?>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<UpdateAdminHandler> _logger;

        public UpdateAdminHandler(QueryFactory db, ILogger<UpdateAdminHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<AdminSummaryDto?> Handle(UpdateAdminCommand request, CancellationToken cancellationToken)
        {
            var affected = await _db.Query("Users")
                .Where("Id", request.Id)
                .Where("Role", (int)UserRole.Admin)
                .UpdateAsync(new
                {
                    request.Username,
                    request.FullName,
                    request.Phone
                }, cancellationToken: cancellationToken);

            if (affected == 0)
                return null;

            _logger.LogInformation("Admin {AdminId} updated", request.Id);

            return new AdminSummaryDto(request.Id, request.Username, request.FullName, request.Phone);
        }
    }
}
