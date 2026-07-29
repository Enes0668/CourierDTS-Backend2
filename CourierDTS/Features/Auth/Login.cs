using MediatR;
using SqlKata.Execution;
using CourierDTS.Auth;
using CourierDTS.Models;

namespace CourierDTS.Features.Auth
{
    // Tek giriş noktası: Users tablosunda sadece Username'e göre arar (Role'e göre
    // ayrı endpoint yok), eşleşme bulunursa dönen Role alanına göre frontend
    // admin panelini mi kurye arayüzünü mü açacağına karar verir.
    public record LoginCommand(string Username, string Password) : IRequest<LoginResult?>;

    public class LoginHandler : IRequestHandler<LoginCommand, LoginResult?>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<LoginHandler> _logger;

        public LoginHandler(QueryFactory db, ILogger<LoginHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<LoginResult?> Handle(LoginCommand request, CancellationToken cancellationToken)
        {
            var user = await _db.Query("Users")
                .Where("Username", request.Username)
                .FirstOrDefaultAsync<User>(cancellationToken: cancellationToken);

            if (user == null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
            {
                _logger.LogWarning("Login failed for username {Username}", request.Username);
                return null;
            }

            var token = SessionStore.CreateSession(user.Role == UserRole.Admin ? "admin" : "courier", user.Id);

            _logger.LogInformation("{Role} {Username} logged in", user.Role, user.Username);
            return new LoginResult(user.Id, user.Username, user.FullName, user.Role, token);
        }
    }
}
