namespace CourierDTS.Features.Admins
{
    // GetAdmins/CreateAdmin/UpdateAdmin'in ortak dönüş şekli - PasswordHash dışarı
    // hiç verilmiyor. Sex/DateOfBirth/ActiveVehicleId/IsActive/LastLat/LastLng gibi
    // sadece Courier'e özel alanlar burada yer almıyor (bkz. User.cs).
    public record AdminSummaryDto(int Id, string Username, string FullName, string Phone);
}
