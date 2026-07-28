using MediatR;
using Microsoft.AspNetCore.Mvc;
using CourierDTS.Dtos;
using CourierDTS.Features.Auth;
using CourierDTS.Features.Couriers;
using CourierDTS.Features.Dashboard;
using CourierDTS.Features.Journeys;
using CourierDTS.Features.Locations;
using CourierDTS.Features.Packages;
using CourierDTS.Features.Telemetry;
using CourierDTS.Features.Vehicles;

namespace CourierDTS.Controllers
{
    // Mühendisin isteği: katmanlara/ayrı controller'lara bölmeden, tüm endpoint'ler tek yerde.
    // Repository Design Pattern yerine MediatR: her endpoint'in iş mantığı ve
    // Dapper/SqlKata sorguları kendi Handler sınıfında izole (bkz. Features/).
    // Controller sadece HTTP <-> Command/Query çevirisi yapıyor.
    // TODO: Azure AD gerçek değerlerle kurulunca [Authorize] geri açılmalı
    // (Program.cs'teki geçici X-Demo-Key middleware'i de kaldırılmalı).
    [ApiController]
    [Route("api")]
    // [Authorize]
    public class ApiController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ApiController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // İlkel giriş kontrolü - gerçek auth (Azure AD) gelince kaldırılacak.
        [HttpPost("admin/login")]
        public async Task<IActionResult> AdminLogin(AdminLoginRequest request)
        {
            var result = await _mediator.Send(new AdminLoginCommand(request.Username, request.Password));
            if (result == null)
                return Unauthorized();

            return Ok(new { adminId = result.UserId, username = result.Username, fullName = result.FullName, token = result.Token });
        }

        // İlkel giriş kontrolü - gerçek auth (Azure AD/cihaz bazlı) gelince kaldırılacak.
        [HttpPost("courier/login")]
        public async Task<IActionResult> CourierLogin(CourierLoginRequest request)
        {
            var result = await _mediator.Send(new CourierLoginCommand(request.Username, request.Password));
            if (result == null)
                return Unauthorized();

            return Ok(new { courierId = result.UserId, username = result.Username, fullName = result.FullName, token = result.Token });
        }

        // Kurye kendi vardiya durumunu (online/offline) değiştirir - mobil app
        // uygulamayı açtığında/kapattığında bunu çağırır. Admin panelinden değil,
        // kuryenin kendi cihazından tetiklenir.
        [HttpPut("courier/active")]
        public async Task<IActionResult> SetCourierActive(SetCourierActiveRequest request)
        {
            var found = await _mediator.Send(new SetCourierActiveCommand(request.CourierId, request.IsActive));
            if (!found)
                return NotFound();

            return Ok(new { courierId = request.CourierId, isActive = request.IsActive });
        }

        // 5.1 Dashboard ve Canlı Takip: o günkü toplam/yoldaki/teslim edilen/hasarlı-
        // kayıp materyal sayıları + aktif kuryelerin doluluk oranları.
        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            return Ok(await _mediator.Send(new GetDashboardSummaryQuery()));
        }

        [HttpGet("locations")]
        public async Task<IActionResult> GetLocations()
        {
            return Ok(await _mediator.Send(new GetLocationsQuery()));
        }

        [HttpPost("locations")]
        public async Task<IActionResult> CreateLocation(LocationRequest request)
        {
            var location = await _mediator.Send(new CreateLocationCommand(
                request.Name, request.Address, request.Latitude, request.Longitude, request.ContactPerson, request.ContactPhone));

            return StatusCode(201, location);
        }

        [HttpPut("locations/{id}")]
        public async Task<IActionResult> UpdateLocation(int id, LocationRequest request)
        {
            var location = await _mediator.Send(new UpdateLocationCommand(
                id, request.Name, request.Address, request.Latitude, request.Longitude, request.ContactPerson, request.ContactPhone));

            if (location == null)
                return NotFound();

            return Ok(location);
        }

        [HttpDelete("locations/{id}")]
        public async Task<IActionResult> DeleteLocation(int id)
        {
            var deleted = await _mediator.Send(new DeleteLocationCommand(id));
            if (!deleted)
                return NotFound();

            return NoContent();
        }

        [HttpGet("vehicles")]
        public async Task<IActionResult> GetVehicles()
        {
            return Ok(await _mediator.Send(new GetVehiclesQuery()));
        }

        [HttpPost("vehicles")]
        public async Task<IActionResult> CreateVehicle(VehicleRequest request)
        {
            var vehicle = await _mediator.Send(new CreateVehicleCommand(request.PlateNumber, request.VehicleType, request.CourierId));
            return StatusCode(201, vehicle);
        }

        [HttpPut("vehicles/{id}")]
        public async Task<IActionResult> UpdateVehicle(int id, VehicleRequest request)
        {
            var vehicle = await _mediator.Send(new UpdateVehicleCommand(id, request.PlateNumber, request.VehicleType, request.CourierId));
            if (vehicle == null)
                return NotFound();

            return Ok(vehicle);
        }

        [HttpDelete("vehicles/{id}")]
        public async Task<IActionResult> DeleteVehicle(int id)
        {
            var outcome = await _mediator.Send(new DeleteVehicleCommand(id));

            return outcome switch
            {
                DeleteVehicleOutcome.NotFound => NotFound(),
                DeleteVehicleOutcome.HasRelatedRecords => BadRequest("Bu araç bir kurye tarafından kullanılıyor/kullanılmış, silinemiyor."),
                _ => NoContent()
            };
        }

        // Admin görünümü: sistemdeki tüm kuryeleri (boşta olanlar dahil) listeler.
        // PasswordHash dışarı hiç verilmiyor (hash olsa bile gereksiz sızıntı).
        [HttpGet("couriers")]
        public async Task<IActionResult> GetCouriers()
        {
            return Ok(await _mediator.Send(new GetCouriersQuery()));
        }

        [HttpPost("couriers")]
        public async Task<IActionResult> CreateCourier(CreateCourierRequest request)
        {
            var courier = await _mediator.Send(new CreateCourierCommand(
                request.Username, request.FullName, request.Sex, request.DateOfBirth, request.Phone, request.ActiveVehicleId, request.Password));

            return StatusCode(201, courier);
        }

        [HttpPut("couriers/{id}")]
        public async Task<IActionResult> UpdateCourier(int id, UpdateCourierRequest request)
        {
            var courier = await _mediator.Send(new UpdateCourierCommand(
                id, request.Username, request.FullName, request.Sex, request.DateOfBirth, request.Phone, request.ActiveVehicleId));

            if (courier == null)
                return NotFound();

            return Ok(courier);
        }

        [HttpDelete("couriers/{id}")]
        public async Task<IActionResult> DeleteCourier(int id)
        {
            var outcome = await _mediator.Send(new DeleteCourierCommand(id));

            return outcome switch
            {
                DeleteCourierOutcome.NotFound => NotFound(),
                // İlişkili kayıtları varsa (paket, sefer geçmişi vb.) silme reddedilir - 500 yerine net cevap.
                DeleteCourierOutcome.HasRelatedRecords => BadRequest("Bu kuryenin ilişkili kayıtları (paket/sefer) olduğu için silinemiyor."),
                _ => NoContent()
            };
        }

        // Kurye Devri (Nakil): sahada kaza/arıza durumunda, kuryenin üzerindeki
        // henüz sonuçlanmamış tüm materyalleri tek istekte başka bir kuryeye devreder.
        [HttpPut("couriers/{fromCourierId}/transfer")]
        public async Task<IActionResult> TransferCourierMaterials(int fromCourierId, TransferCourierMaterialsRequest request)
        {
            var result = await _mediator.Send(new TransferCourierMaterialsCommand(fromCourierId, request.ToCourierId));

            return result.Outcome switch
            {
                TransferCourierMaterialsOutcome.FromCourierNotFound => NotFound("Devredilecek kurye bulunamadı."),
                TransferCourierMaterialsOutcome.ToCourierNotFound => NotFound("Hedef kurye bulunamadı."),
                _ => Ok(new { transferredCount = result.TransferredCount })
            };
        }

        // Paket burada kuryeye atanmadan, havuza (Pending, AssignedCourierId: null)
        // düşecek şekilde oluşturuluyor - atama ayrı bir işlem.
        [HttpPost("packages")]
        public async Task<IActionResult> CreatePackage(CreatePackageRequest request)
        {
            var package = await _mediator.Send(new CreatePackageCommand(
                request.Barcode, request.Description, request.Priority, request.PickupLocationId, request.DropoffLocationId));

            return StatusCode(201, package);
        }

        // Admin görünümü: tek bir kuryeyle sınırlı değil, tüm paketleri gösterir -
        // Delivered/Cancelled dahil, kuryenin aktif görev listesinden (mypackages) farklı.
        // AssignedCourierId: null olanlar "havuzdaki" paketleri temsil ediyor.
        [HttpGet("packages")]
        public async Task<IActionResult> GetAllPackages()
        {
            return Ok(await _mediator.Send(new GetAllPackagesQuery()));
        }

        [HttpPut("packages/{id}")]
        public async Task<IActionResult> UpdatePackage(int id, UpdatePackageRequest request)
        {
            var package = await _mediator.Send(new UpdatePackageCommand(
                id, request.Barcode, request.Description, request.Priority, request.PickupLocationId, request.DropoffLocationId));

            if (package == null)
                return NotFound();

            return Ok(package);
        }

        // Paketi bir kuryeye atar ya da (CourierId: null gönderilirse) havuza geri döndürür.
        [HttpPut("packages/{id}/assign")]
        public async Task<IActionResult> AssignCourier(int id, AssignCourierRequest request)
        {
            var package = await _mediator.Send(new AssignCourierCommand(id, request.CourierId));
            if (package == null)
                return NotFound();

            return Ok(package);
        }

        // Toplu Atama: client tarafında lokasyon bazlı filtrelenip seçilen bir grup
        // materyali tek istekte bir kuryeye atar (ya da CourierId: null ile havuza döndürür).
        [HttpPut("packages/bulk-assign")]
        public async Task<IActionResult> BulkAssignCourier(BulkAssignCourierRequest request)
        {
            var count = await _mediator.Send(new BulkAssignCourierCommand(request.PackageIds, request.CourierId));
            return Ok(new { assignedCount = count });
        }

        [HttpDelete("packages/{id}")]
        public async Task<IActionResult> DeletePackage(int id)
        {
            var outcome = await _mediator.Send(new DeletePackageCommand(id));

            return outcome switch
            {
                DeletePackageOutcome.NotFound => NotFound(),
                // PackageHistories -> Package FK'si Restrict, yani geçmişi olan bir
                // paket silinemiyor (chain-of-custody). Kullanıcıya 500 yerine net bir cevap.
                DeletePackageOutcome.HasRelatedRecords => BadRequest("Bu paketin geçmiş kaydı olduğu için silinemiyor."),
                _ => NoContent()
            };
        }

        [HttpGet("packages/mypackages")]
        public async Task<IActionResult> GetMyPackages([FromQuery] int courierId)
        {
            return Ok(await _mediator.Send(new GetMyPackagesQuery(courierId)));
        }

        // Nokta Atışı Rota İzleme: haritada bir materyal (barkod) aratıldığında,
        // yalnızca o materyal kuryenin zimmetindeyken geçilen güzergahı döner.
        [HttpGet("packages/route")]
        public async Task<IActionResult> GetMaterialRoute([FromQuery] string barcode)
        {
            var route = await _mediator.Send(new GetMaterialRouteQuery(barcode));
            if (route == null)
                return NotFound();

            return Ok(route);
        }

        // Admin görünümü: chain-of-custody geçmişi - hangi paket, ne zaman,
        // hangi eylemle güncellendi (asla silinmeyen kayıt). packageId verilirse
        // sadece o paketin geçmişiyle sınırlanır (ör. "bu paket ne zaman PickedUp
        // oldu" sorusu için).
        [HttpGet("packagehistories")]
        public async Task<IActionResult> GetPackageHistories([FromQuery] int? packageId)
        {
            return Ok(await _mediator.Send(new GetPackageHistoriesQuery(packageId)));
        }

        [HttpPost("packages/syncactions")]
        public async Task<IActionResult> SyncActions(SyncActionsRequest request)
        {
            await _mediator.Send(new SyncActionsCommand(request));
            return Ok();
        }

        [HttpPost("journeys/start")]
        public async Task<IActionResult> StartJourney(StartJourneyRequest request)
        {
            var journeyId = await _mediator.Send(new StartJourneyCommand(request.CourierId, request.StartLocationId, request.EndLocationId));
            if (journeyId == null)
                return BadRequest("Kuryenin zaten aktif bir seferi var, yeni sefer başlatılamaz.");

            return Ok(new { journeyId });
        }

        // Kurye hedefe yaklaşınca mobil app'te çıkan "Bitir" butonuna basınca çağrılır.
        [HttpPut("journeys/{id}/complete")]
        public async Task<IActionResult> CompleteJourney(int id)
        {
            var outcome = await _mediator.Send(new CompleteJourneyCommand(id));

            return outcome switch
            {
                CompleteJourneyOutcome.NotFound => NotFound(),
                CompleteJourneyOutcome.AlreadyFinished => BadRequest("Bu sefer zaten tamamlanmış/iptal edilmiş."),
                CompleteJourneyOutcome.HasUndeliveredMaterials => BadRequest("Kurye üzerinde henüz teslim edilmemiş materyal varken sefer sonlandırılamaz."),
                _ => NoContent()
            };
        }

        // Admin görünümü: tüm seferleri (iş emirlerini) listeler, en yeniden eskiye.
        // courierId verilirse sadece o kuryeye ait seferlerle sınırlanır. Buradan
        // alınan Id ile GET /api/telemetry?journeyId=X çağrılıp o seferin GPS
        // rotasına ulaşılabilir.
        [HttpGet("journeys")]
        public async Task<IActionResult> GetJourneys([FromQuery] int? courierId)
        {
            return Ok(await _mediator.Send(new GetJourneysQuery(courierId)));
        }

        // Admin görünümü: bir seferin GPS geçmişini, zaman sırasına göre döner
        // (haritada rota çizmek için).
        [HttpGet("telemetry")]
        public async Task<IActionResult> GetTelemetry([FromQuery] int journeyId)
        {
            return Ok(await _mediator.Send(new GetTelemetryQuery(journeyId)));
        }

        [HttpPost("telemetry/batch")]
        public async Task<IActionResult> TelemetryBatch(TelemetryBatchRequest request)
        {
            await _mediator.Send(new TelemetryBatchCommand(request));
            return Ok();
        }
    }
}
