using MediatR;
using SqlKata.Execution;
using CourierDTS.Common;
using CourierDTS.Models;

namespace CourierDTS.Features.Packages
{
    // Paket burada kuryeye atanmadan, havuza (Pending, AssignedCourierId: null)
    // düşecek şekilde oluşturuluyor - atama ayrı bir işlem.
    public record CreatePackageCommand(
        string Barcode,
        string Title,
        string Description,
        short Priority,
        int PickupLocationId,
        int DropoffLocationId) : IRequest<Material>;

    public class CreatePackageHandler : IRequestHandler<CreatePackageCommand, Material>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<CreatePackageHandler> _logger;

        public CreatePackageHandler(QueryFactory db, ILogger<CreatePackageHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<Material> Handle(CreatePackageCommand request, CancellationToken cancellationToken)
        {
            var createdAt = TurkeyTime.Now;

            var newId = await _db.Query("Materials").InsertGetIdAsync<int>(new
            {
                request.Barcode,
                request.Title,
                request.Description,
                request.Priority,
                PickupLocId = request.PickupLocationId,
                DropoffLocId = request.DropoffLocationId,
                Status = (int)PackageStatus.Pending,
                CreatedAt = createdAt
            }, cancellationToken: cancellationToken);

            var package = new Material
            {
                Id = newId,
                Barcode = request.Barcode,
                Title = request.Title,
                Description = request.Description,
                Priority = request.Priority,
                PickupLocId = request.PickupLocationId,
                DropoffLocId = request.DropoffLocationId,
                Status = PackageStatus.Pending,
                CreatedAt = createdAt
            };

            _logger.LogInformation("Package {PackageId} created (havuzda, atanmamış)", package.Id);

            return package;
        }
    }
}
