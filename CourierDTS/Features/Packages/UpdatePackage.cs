using MediatR;
using SqlKata.Execution;
using CourierDTS.Models;

namespace CourierDTS.Features.Packages
{
    public record UpdatePackageCommand(
        int Id,
        string Barcode,
        string Title,
        string Description,
        short Priority,
        int PickupLocationId,
        int DropoffLocationId) : IRequest<Material?>;

    public class UpdatePackageHandler : IRequestHandler<UpdatePackageCommand, Material?>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<UpdatePackageHandler> _logger;

        public UpdatePackageHandler(QueryFactory db, ILogger<UpdatePackageHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<Material?> Handle(UpdatePackageCommand request, CancellationToken cancellationToken)
        {
            var affected = await _db.Query("Materials").Where("Id", request.Id).UpdateAsync(new
            {
                request.Barcode,
                request.Title,
                request.Description,
                request.Priority,
                PickupLocId = request.PickupLocationId,
                DropoffLocId = request.DropoffLocationId
            }, cancellationToken: cancellationToken);

            if (affected == 0)
                return null;

            var package = await _db.Query("Materials").Where("Id", request.Id).FirstOrDefaultAsync<Material>(cancellationToken: cancellationToken);

            _logger.LogInformation("Package {PackageId} updated", request.Id);

            return package;
        }
    }
}
