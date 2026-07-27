using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Couriers
{
    // Kurye kendi vardiya durumunu (online/offline) değiştirir - mobil app
    // uygulamayı açtığında/kapattığında bunu çağırır.
    public record SetCourierActiveCommand(int CourierId, bool IsActive) : IRequest<bool>;

    public class SetCourierActiveHandler : IRequestHandler<SetCourierActiveCommand, bool>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<SetCourierActiveHandler> _logger;

        public SetCourierActiveHandler(QueryFactory db, ILogger<SetCourierActiveHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<bool> Handle(SetCourierActiveCommand request, CancellationToken cancellationToken)
        {
            var affected = await _db.Query("Users")
                .Where("Id", request.CourierId)
                .Where("Role", (int)UserRole.Courier)
                .UpdateAsync(new
                {
                    request.IsActive
                }, cancellationToken: cancellationToken);

            if (affected == 0)
                return false;

            _logger.LogInformation("Courier {CourierId} active status set to {IsActive}", request.CourierId, request.IsActive);

            return true;
        }
    }
}
