namespace CourierDTS.Features.Couriers
{
    // GetCouriers/CreateCourier/UpdateCourier'ın ortak dönüş şekli - PasswordHash
    // dışarı hiç verilmiyor (hash olsa bile gereksiz sızıntı).
    public record CourierSummaryDto(
        int Id,
        string Username,
        string FullName,
        char? Sex,
        DateOnly? DateOfBirth,
        string Phone,
        bool? IsActive,
        double? LastLat,
        double? LastLng,
        int? ActiveVehicleId);
}
