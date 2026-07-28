using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Couriers
{
    public enum TransferCourierMaterialsOutcome
    {
        FromCourierNotFound,
        ToCourierNotFound,
        Transferred
    }

    public record TransferCourierMaterialsResult(TransferCourierMaterialsOutcome Outcome, int TransferredCount);

    // Kurye Devri (Nakil): sahada kaza/arıza durumunda, bir kuryenin üzerindeki
    // henüz sonuçlanmamış (Delivered/Cancelled/Damaged/Lost dışındaki) tüm
    // materyalleri tek işlemde başka bir kuryeye devreder. Çanta (Bags) yapısına
    // ihtiyaç duyulmuyor - doğrudan AssignedCourierId güncelleniyor.
    public record TransferCourierMaterialsCommand(int FromCourierId, int ToCourierId) : IRequest<TransferCourierMaterialsResult>;

    public class TransferCourierMaterialsHandler : IRequestHandler<TransferCourierMaterialsCommand, TransferCourierMaterialsResult>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<TransferCourierMaterialsHandler> _logger;

        public TransferCourierMaterialsHandler(QueryFactory db, ILogger<TransferCourierMaterialsHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<TransferCourierMaterialsResult> Handle(TransferCourierMaterialsCommand request, CancellationToken cancellationToken)
        {
            var fromCourier = await _db.Query("Users")
                .Where("Id", request.FromCourierId)
                .Where("Role", (int)UserRole.Courier)
                .FirstOrDefaultAsync<User>(cancellationToken: cancellationToken);

            if (fromCourier == null)
                return new TransferCourierMaterialsResult(TransferCourierMaterialsOutcome.FromCourierNotFound, 0);

            var toCourier = await _db.Query("Users")
                .Where("Id", request.ToCourierId)
                .Where("Role", (int)UserRole.Courier)
                .FirstOrDefaultAsync<User>(cancellationToken: cancellationToken);

            if (toCourier == null)
                return new TransferCourierMaterialsResult(TransferCourierMaterialsOutcome.ToCourierNotFound, 0);

            var transferredCount = await _db.Query("Materials")
                .Where("AssignedCourierId", request.FromCourierId)
                .Where("Status", "<>", (int)PackageStatus.Delivered)
                .Where("Status", "<>", (int)PackageStatus.Cancelled)
                .Where("Status", "<>", (int)PackageStatus.Damaged)
                .Where("Status", "<>", (int)PackageStatus.Lost)
                .UpdateAsync(new
                {
                    AssignedCourierId = request.ToCourierId
                }, cancellationToken: cancellationToken);

            _logger.LogInformation("Transferred {Count} materials from courier {FromCourierId} to courier {ToCourierId}",
                transferredCount, request.FromCourierId, request.ToCourierId);

            return new TransferCourierMaterialsResult(TransferCourierMaterialsOutcome.Transferred, transferredCount);
        }
    }
}
