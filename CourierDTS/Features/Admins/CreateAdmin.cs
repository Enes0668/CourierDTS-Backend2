using MediatR;
using SqlKata.Execution;
using CourierDTS.Auth;
using CourierDTS.Common;
using CourierDTS.Models;

namespace CourierDTS.Features.Admins
{
    public record CreateAdminCommand(string Username, string FullName, string Phone, string Password) : IRequest<AdminSummaryDto>;

    public class CreateAdminHandler : IRequestHandler<CreateAdminCommand, AdminSummaryDto>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<CreateAdminHandler> _logger;

        public CreateAdminHandler(QueryFactory db, ILogger<CreateAdminHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<AdminSummaryDto> Handle(CreateAdminCommand request, CancellationToken cancellationToken)
        {
            var passwordHash = PasswordHasher.Hash(request.Password);

            var newId = await _db.Query("Users").InsertGetIdAsync<int>(new
            {
                Role = (int)UserRole.Admin,
                request.Username,
                request.FullName,
                request.Phone,
                PasswordHash = passwordHash,
                CreatedAt = TurkeyTime.Now
            }, cancellationToken: cancellationToken);

            _logger.LogInformation("Admin {AdminId} created ({Username} - {FullName})", newId, request.Username, request.FullName);

            return new AdminSummaryDto(newId, request.Username, request.FullName, request.Phone);
        }
    }
}
