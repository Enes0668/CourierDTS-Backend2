using MediatR;
using SqlKata.Execution;
using CourierDTS.Auth;
using CourierDTS.Models;

namespace CourierDTS.Features.Auth
{
    // İlkel giriş kontrolü - gerçek auth (Azure AD) gelince kaldırılacak.
    public record AdminLoginCommand(string Username, string Password) : IRequest<LoginResult?>;

    public class AdminLoginHandler : IRequestHandler<AdminLoginCommand, LoginResult?>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<AdminLoginHandler> _logger;

        public AdminLoginHandler(QueryFactory db, ILogger<AdminLoginHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<LoginResult?> Handle(AdminLoginCommand request, CancellationToken cancellationToken)
        {
            var admin = await _db.Query("Users")
                .Where("Role", (int)UserRole.Admin)
                .Where("Username", request.Username)
                .FirstOrDefaultAsync<User>(cancellationToken: cancellationToken);

            if (admin == null || !PasswordHasher.Verify(request.Password, admin.PasswordHash))
            {
                _logger.LogWarning("Admin login failed for username {Username}", request.Username);
                return null;
            }

            var token = SessionStore.CreateSession("admin", admin.Id);

            _logger.LogInformation("Admin {Username} logged in", admin.Username);
            return new LoginResult(admin.Id, admin.Username, admin.FullName, token);
        }
    }
}
