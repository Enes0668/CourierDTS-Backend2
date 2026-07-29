using MediatR;
using SqlKata.Execution;
using CourierDTS.Common;
using CourierDTS.Dtos;
using CourierDTS.Models;

namespace CourierDTS.Features.Packages
{
    public record SyncActionsCommand(SyncActionsRequest Request) : IRequest<int>;

    public class SyncActionsHandler : IRequestHandler<SyncActionsCommand, int>
    {
        private readonly QueryFactory _db;
        private readonly ILogger<SyncActionsHandler> _logger;

        public SyncActionsHandler(QueryFactory db, ILogger<SyncActionsHandler> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<int> Handle(SyncActionsCommand command, CancellationToken cancellationToken)
        {
            var request = command.Request;

            // Çevrimdışı kuyruktan gelen eylemler varış sırasına göre değil,
            // gerçek zamanına (ActionTime) göre uygulanmalı.
            var orderedActions = request.Actions.OrderBy(a => a.ActionTime).ToList();

            // Tüm eylemler tek bir işlemde (transaction) uygulanır - hep-ya-da-hiç garantisi.
            using var transaction = _db.Connection.BeginTransaction();
            try
            {
                foreach (var action in orderedActions)
                {
                    var package = await _db.Query("Materials").Where("Id", action.PackageId).FirstOrDefaultAsync<Material>(transaction);
                    if (package == null)
                    {
                        _logger.LogWarning("Sync-actions: Package {PackageId} not found, skipped", action.PackageId);
                        continue;
                    }

                    // Merkezi Doğrulama (API Validation): "Bu materyal bu hastaneye mi
                    // ait?" kontrolü tamamen sunucuda yapılıyor - PickedUp, paketin
                    // gerçek PickupLocId'sinden; Delivered, gerçek DropoffLocId'sinden
                    // başka bir yerde bildirilirse reddedilir (mobil cihaza güvenilmiyor).
                    if (action.ActionType == PackageActionType.PickedUp && action.LocationId != package.PickupLocId)
                    {
                        _logger.LogWarning(
                            "Sync-actions: location mismatch for package {PackageId} PickedUp - expected {ExpectedLocationId}, got {ActualLocationId}",
                            action.PackageId, package.PickupLocId, action.LocationId);
                        continue;
                    }

                    if (action.ActionType == PackageActionType.Delivered && action.LocationId != package.DropoffLocId)
                    {
                        _logger.LogWarning(
                            "Sync-actions: location mismatch for package {PackageId} Delivered - expected {ExpectedLocationId}, got {ActualLocationId}",
                            action.PackageId, package.DropoffLocId, action.LocationId);
                        continue;
                    }

                    // Yakınlık doğrulaması: checkin endpoint'i sadece ekranı açmadan
                    // önceki ön kontroldü - kurye o an gerçekten orada mı, asıl işlem
                    // (PickedUp/Delivered) sırasında sunucu tekrar doğruluyor.
                    if (action.ActionType is PackageActionType.PickedUp or PackageActionType.Delivered)
                    {
                        var actionLocation = await _db.Query("Locations").Where("Id", action.LocationId).FirstOrDefaultAsync<Location>(transaction);
                        if (actionLocation == null)
                        {
                            _logger.LogWarning("Sync-actions: location {LocationId} not found, skipped", action.LocationId);
                            continue;
                        }

                        var distance = GeoDistance.Meters(actionLocation.Latitude, actionLocation.Longitude, action.Latitude, action.Longitude);
                        if (distance > CourierDTS.Features.Locations.CheckLocationProximityHandler.ProximityThresholdMeters)
                        {
                            _logger.LogWarning(
                                "Sync-actions: courier {CourierId} too far from location {LocationId} for package {PackageId} - {Distance}m",
                                request.CourierId, action.LocationId, action.PackageId, distance);
                            continue;
                        }
                    }

                    try
                    {
                        if (action.ActionType == PackageActionType.Cancelled)
                            package.Cancel();
                        else
                            package.Status = MapActionToStatus(action.ActionType);
                    }
                    catch (InvalidOperationException ex)
                    {
                        _logger.LogWarning(ex, "Sync-actions: invalid transition for package {PackageId}", action.PackageId);
                        continue;
                    }

                    // Paketin şu anki/son seferini de güncelliyoruz - bu action hangi
                    // journey'nin bir parçası olarak geldiyse paket artık ona bağlı.
                    // AssignedCourierId her zaman eylemi yapan kuryeye set ediliyor -
                    // havuzdaki (AssignedCourierId: null) bir paketi kurye üzerine
                    // aldığında otomatik ona atanır. Zaten kendine atanmış bir paketi
                    // işliyorsa bu bir değişiklik yaratmaz, sorun teşkil etmez.
                    await _db.Query("Materials").Where("Id", action.PackageId).UpdateAsync(new
                    {
                        Status = (int)package.Status,
                        JourneyId = request.JourneyId,
                        AssignedCourierId = request.CourierId
                    }, transaction);

                    await _db.Query("Material_Logs").InsertAsync(new
                    {
                        JourneyId = request.JourneyId,
                        PackageId = action.PackageId,
                        request.CourierId,
                        action.LocationId,
                        ActionType = (int)action.ActionType,
                        action.ActionTime,
                        action.Notes
                    }, transaction);
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }

            _logger.LogInformation("Synced {Count} actions for journey {JourneyId}", orderedActions.Count, request.JourneyId);

            return orderedActions.Count;
        }

        private static PackageStatus MapActionToStatus(PackageActionType actionType) => actionType switch
        {
            PackageActionType.PickedUp => PackageStatus.PickedUp,
            PackageActionType.InTransit => PackageStatus.InTransit,
            PackageActionType.Delivered => PackageStatus.Delivered,
            PackageActionType.Cancelled => PackageStatus.Cancelled,
            PackageActionType.Damaged => PackageStatus.Damaged,
            PackageActionType.Lost => PackageStatus.Lost,
            _ => throw new ArgumentOutOfRangeException(nameof(actionType))
        };
    }
}
