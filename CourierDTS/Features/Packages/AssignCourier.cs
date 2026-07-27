using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Packages
{
    // Paketi bir kuryeye atar ya da (CourierId: null gönderilirse) havuza geri döndürür.
    public record AssignCourierCommand(int PackageId, int? CourierId) : IRequest<Material?>;

    public class AssignCourierHandler : IRequestHandler<AssignCourierCommand, Material?>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<AssignCourierHandler> _logger;

        public AssignCourierHandler(QueryFactory db, ILogger<AssignCourierHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<Material?> Handle(AssignCourierCommand request, CancellationToken cancellationToken)
        {
            var affected = await _db.Query("Materials").Where("Id", request.PackageId).UpdateAsync(new
            {
                AssignedCourierId = request.CourierId
            }, cancellationToken: cancellationToken);

            if (affected == 0)
                return null;

            var package = await _db.Query("Materials").Where("Id", request.PackageId).FirstOrDefaultAsync<Material>(cancellationToken: cancellationToken);

            _logger.LogInformation("Package {PackageId} assigned to courier {CourierId}", request.PackageId, request.CourierId);

            return package;
        }
    }
}
