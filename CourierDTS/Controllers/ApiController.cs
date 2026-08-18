using MediatR;
using Microsoft.AspNetCore.Mvc;
using CourierDTS.Dtos;
using CourierDTS.Features.Admins;
using CourierDTS.Features.Auth;
using CourierDTS.Features.Couriers;
using CourierDTS.Features.Dashboard;
using CourierDTS.Features.Journeys;
using CourierDTS.Features.Locations;
using CourierDTS.Features.Packages;
using CourierDTS.Features.Telemetry;
using CourierDTS.Features.Vehicles;
using CourierDTS.Models;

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

        // Tek giriş noktası - Users tablosunda Username'e göre arar, dönen Role'e
        // göre frontend admin panelini mi kurye arayüzünü mü açacağına karar verir.
        // İlkel giriş kontrolü - gerçek auth (Azure AD) gelince kaldırılacak.
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            var result = await _mediator.Send(new LoginCommand(request.Username, request.Password));
            if (result == null)
                return Unauthorized();

            return Ok(new
            {
                userId = result.UserId,
                username = result.Username,
                fullName = result.FullName,
                role = result.Role.ToString(),
                token = result.Token
            });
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

        // Kurye ana ekranı: kendine atanmış araçları listeler.
        [HttpGet("courier/vehicles")]
        public async Task<IActionResult> GetMyVehicles([FromQuery] int courierId)
        {
            return Ok(await _mediator.Send(new GetMyVehiclesQuery(courierId)));
        }

        // Kurye, kendine atanmış araçlardan birini aktif araç olarak seçer.
        [HttpPut("courier/active-vehicle")]
        public async Task<IActionResult> SetCourierActiveVehicle(SetCourierActiveVehicleRequest request)
        {
            var outcome = await _mediator.Send(new SetCourierActiveVehicleCommand(request.CourierId, request.VehicleId));

            return outcome switch
            {
                SetCourierActiveVehicleOutcome.CourierNotFound => NotFound("Kurye bulunamadı."),
                SetCourierActiveVehicleOutcome.VehicleNotAssignedToCourier => BadRequest("Bu araç bu kuryeye atanmamış."),
                _ => Ok(new { courierId = request.CourierId, activeVehicleId = request.VehicleId })
            };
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

        // "Etkileşime geç": kurye seçtiği lokasyona (kendi GPS'ine göre) yeterince
        // yakın mı kontrol eder - paket al/bırak sekmesi ancak bu onaylanırsa açılmalı.
        [HttpPost("locations/{id}/checkin")]
        public async Task<IActionResult> CheckLocationProximity(int id, LocationCheckInRequest request)
        {
            var result = await _mediator.Send(new CheckLocationProximityQuery(id, request.Latitude, request.Longitude));
            if (!result.Found)
                return NotFound();

            if (!result.WithinRange)
                return BadRequest(new
                {
                    message = "Lütfen seçilen konumda olduğunuzdan emin olun, konuma biraz daha yaklaşın, eğer bir hata olduğunu düşünüyorsanız yöneticinizle iletişime geçin.",
                    distanceMeters = result.DistanceMeters
                });

            return Ok(new { withinRange = true, distanceMeters = result.DistanceMeters });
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

        // Admin hesabı yönetimi - Username/FullName/Phone/Password dışında
        // Courier'e özel alanlar (Sex, DateOfBirth, ActiveVehicleId vb.) burada yok.
        [HttpGet("admins")]
        public async Task<IActionResult> GetAdmins()
        {
            return Ok(await _mediator.Send(new GetAdminsQuery()));
        }

        [HttpPost("admins")]
        public async Task<IActionResult> CreateAdmin(CreateAdminRequest request)
        {
            var admin = await _mediator.Send(new CreateAdminCommand(request.Username, request.FullName, request.Phone, request.Password));
            return StatusCode(201, admin);
        }

        [HttpPut("admins/{id}")]
        public async Task<IActionResult> UpdateAdmin(int id, UpdateAdminRequest request)
        {
            var admin = await _mediator.Send(new UpdateAdminCommand(id, request.Username, request.FullName, request.Phone));
            if (admin == null)
                return NotFound();

            return Ok(admin);
        }

        // Son admin hesabı silinemez - aksi halde sisteme kimse giremez.
        [HttpDelete("admins/{id}")]
        public async Task<IActionResult> DeleteAdmin(int id)
        {
            var outcome = await _mediator.Send(new DeleteAdminCommand(id));

            return outcome switch
            {
                DeleteAdminOutcome.NotFound => NotFound(),
                DeleteAdminOutcome.LastAdmin => BadRequest("Sistemde en az bir admin hesabı kalmalı, bu hesap silinemiyor."),
                DeleteAdminOutcome.HasRelatedRecords => BadRequest("Bu hesabın ilişkili kayıtları olduğu için silinemiyor."),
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

        // Admin görünümü: "kimin elinde ne var" - courierId verilmezse aktif tüm
        // kuryeler ve elindeki paketler, verilirse tek bir kurye için.
        [HttpGet("couriers/onhand")]
        public async Task<IActionResult> GetCouriersOnHand([FromQuery] int? courierId)
        {
            return Ok(await _mediator.Send(new GetCouriersOnHandQuery(courierId)));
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
                request.Barcode, request.Title, request.Description, request.Priority, request.PickupLocationId, request.DropoffLocationId));

            return StatusCode(201, package);
        }

        // Admin görünümü: tek bir kuryeyle sınırlı değil, tüm paketleri gösterir -
        // Delivered/Cancelled dahil, kuryenin aktif görev listesinden (mypackages) farklı.
        // AssignedCourierId: null olanlar "havuzdaki" paketleri temsil ediyor.
        [HttpGet("packages")]
        public async Task<IActionResult> GetAllPackages([FromQuery] PackageStatus? status, [FromQuery] int? courierId, [FromQuery] int? page, [FromQuery] int? pageSize)
        {
            return Ok(await _mediator.Send(new GetAllPackagesQuery(status, courierId, page, pageSize)));
        }

        [HttpPut("packages/{id}")]
        public async Task<IActionResult> UpdatePackage(int id, UpdatePackageRequest request)
        {
            var package = await _mediator.Send(new UpdatePackageCommand(
                id, request.Barcode, request.Title, request.Description, request.Priority, request.PickupLocationId, request.DropoffLocationId));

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
        // POST: barkod (tıbbi numune kimliği) URL'de/access log'larda kalmasın diye body'de.
        [HttpPost("packages/route")]
        public async Task<IActionResult> GetMaterialRoute(GetMaterialRouteRequest request)
        {
            var route = await _mediator.Send(new GetMaterialRouteQuery(request.Barcode));
            if (route == null)
                return NotFound();

            return Ok(route);
        }

        // Admin görünümü: chain-of-custody geçmişi - hangi paket, ne zaman,
        // hangi eylemle güncellendi (asla silinmeyen kayıt). packageId verilirse
        // sadece o paketin geçmişiyle sınırlanır (ör. "bu paket ne zaman PickedUp
        // oldu" sorusu için).
        // POST: packageId URL'de/access log'larda kalmasın diye body'de.
        [HttpPost("packagehistories")]
        public async Task<IActionResult> GetPackageHistories(GetPackageHistoriesRequest request)
        {
            return Ok(await _mediator.Send(new GetPackageHistoriesQuery(request.PackageId, request.Page, request.PageSize)));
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
            var result = await _mediator.Send(new StartJourneyCommand(
                request.CourierId, request.StartLocationId, request.StartLatitude, request.StartLongitude,
                request.EndLocationId, request.MaterialIds, request.PlannedPath, request.PlannedDistanceMeters));

            return result.Outcome switch
            {
                StartJourneyOutcome.AlreadyActive => BadRequest("Kuryenin zaten aktif bir seferi var, yeni sefer başlatılamaz."),
                StartJourneyOutcome.InvalidStartLocation => BadRequest("Geçersiz başlangıç konumu (startLocationId)."),
                StartJourneyOutcome.InvalidEndLocation => BadRequest("Geçersiz hedef konum (endLocationId)."),
                _ => Ok(new { journeyId = result.JourneyId })
            };
        }

        // Kurye planlanan rotadan sapıp farklı bir yol tercih ettiğinde, frontend'in
        // yeniden çizdiği güzergah buradan gönderilir - sefer için "güncel" plan olur.
        [HttpPut("journeys/{id}/replan")]
        public async Task<IActionResult> ReplanJourneyRoute(int id, ReplanJourneyRouteRequest request)
        {
            var outcome = await _mediator.Send(new ReplanJourneyRouteCommand(id, request.PlannedPath, request.PlannedDistanceMeters, request.EndLocationId));

            return outcome switch
            {
                ReplanJourneyRouteOutcome.NotFound => NotFound(),
                ReplanJourneyRouteOutcome.NotInProgress => BadRequest("Bu sefer artık aktif değil."),
                ReplanJourneyRouteOutcome.InvalidEndLocation => BadRequest("Geçersiz hedef konum (endLocationId)."),
                _ => NoContent()
            };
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

        // "Emin misin?" onayından sonra yolculuğu iptal eder. Body opsiyonel -
        // kuryenin iptal sebebi olarak yazdığı not (varsa) buradan gelir.
        [HttpPut("journeys/{id}/cancel")]
        public async Task<IActionResult> CancelJourney(int id, CancelJourneyRequest? request)
        {
            var outcome = await _mediator.Send(new CancelJourneyCommand(id, request?.Notes));

            return outcome switch
            {
                CancelJourneyOutcome.NotFound => NotFound(),
                CancelJourneyOutcome.AlreadyFinished => BadRequest("Bu sefer zaten tamamlanmış/iptal edilmiş."),
                _ => NoContent()
            };
        }

        // Admin görünümü: tüm seferleri (iş emirlerini) listeler, en yeniden eskiye.
        // courierId verilirse sadece o kuryeye ait seferlerle sınırlanır. Buradan
        // alınan Id ile POST /api/telemetry (body: { journeyId }) çağrılıp o seferin
        // GPS rotasına ulaşılabilir.
        [HttpGet("journeys")]
        public async Task<IActionResult> GetJourneys([FromQuery] int? courierId, [FromQuery] JourneyStatus? status, [FromQuery] int? page, [FromQuery] int? pageSize)
        {
            return Ok(await _mediator.Send(new GetJourneysQuery(courierId, status, page, pageSize)));
        }

        // Admin görünümü: bir seferin GPS geçmişini, zaman sırasına göre döner
        // (haritada rota çizmek için).
        // POST: journeyId (kuryenin konum geçmişine erişen bir kimlik) URL'de/access
        // log'larda kalmasın diye body'de.
        [HttpPost("telemetry")]
        public async Task<IActionResult> GetTelemetry(GetTelemetryRequest request)
        {
            return Ok(await _mediator.Send(new GetTelemetryQuery(request.JourneyId)));
        }

        // Kurye hedefe yaklaştığında frontend'in "Hedefe Vardım" butonunu otomatik
        // çıkarabilmesi için, her telemetri cevabında isArrived dönülüyor.
        [HttpPost("telemetry/batch")]
        public async Task<IActionResult> TelemetryBatch(TelemetryBatchRequest request)
        {
            var result = await _mediator.Send(new TelemetryBatchCommand(request));
            return Ok(new { storedCount = result.StoredCount, isArrived = result.IsArrived, distanceMeters = result.DistanceMeters });
        }
    }
}
