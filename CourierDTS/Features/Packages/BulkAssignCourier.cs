using MediatR;
using SqlKata.Execution;

namespace CourierDTS.Features.Packages
{
    // Toplu Atama: lokasyon bazlı filtrelemeyle (client tarafında) seçilen boştaki
    // materyaller topluca bir kuryeye atanır ya da (CourierId: null) havuza geri döner.
    public record BulkAssignCourierCommand(List<int> PackageIds, int? CourierId) : IRequest<int>;

    public class BulkAssignCourierHandler : IRequestHandler<BulkAssignCourierCommand, int>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<BulkAssignCourierHandler> _logger;

        public BulkAssignCourierHandler(QueryFactory db, ILogger<BulkAssignCourierHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<int> Handle(BulkAssignCourierCommand request, CancellationToken cancellationToken)
        {
            if (request.PackageIds.Count == 0)
                return 0;

            var affected = await _db.Query("Materials")
                .WhereIn("Id", request.PackageIds)
                .UpdateAsync(new
                {
                    AssignedCourierId = request.CourierId
                }, cancellationToken: cancellationToken);

            _logger.LogInformation("Bulk-assigned {Count} packages to courier {CourierId}", affected, request.CourierId);

            return affected;
        }
    }
}
