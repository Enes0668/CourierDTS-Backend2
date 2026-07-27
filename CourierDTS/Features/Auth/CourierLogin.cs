using MediatR;
using SqlKata.Execution;
using CourierDTS.Auth;
using CourierDTS.Models;

namespace CourierDTS.Features.Auth
{
    // İlkel giriş kontrolü - gerçek auth (Azure AD/cihaz bazlı) gelince kaldırılacak.
    public record CourierLoginCommand(string Username, string Password) : IRequest<LoginResult?>;

    public class CourierLoginHandler : IRequestHandler<CourierLoginCommand, LoginResult?>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<CourierLoginHandler> _logger;

        public CourierLoginHandler(QueryFactory db, ILogger<CourierLoginHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<LoginResult?> Handle(CourierLoginCommand request, CancellationToken cancellationToken)
        {
            var courier = await _db.Query("Users")
                .Where("Role", (int)UserRole.Courier)
                .Where("Username", request.Username)
                .FirstOrDefaultAsync<User>(cancellationToken: cancellationToken);

            if (courier == null || !PasswordHasher.Verify(request.Password, courier.PasswordHash))
            {
                _logger.LogWarning("Courier login failed for username {Username}", request.Username);
                return null;
            }

            var token = SessionStore.CreateSession("courier", courier.Id);

            _logger.LogInformation("Courier {Username} logged in", courier.Username);
            return new LoginResult(courier.Id, courier.Username, courier.FullName, token);
        }
    }
}
