using CourierDTS.Models;

namespace CourierDTS.Features.Auth
{
    // Tek /api/login endpoint'inin dönüş şekli - Role, frontend'in admin mi kurye
    // mi arayüzü açacağına karar vermesi için dönüyor.
    public record LoginResult(int UserId, string Username, string FullName, UserRole Role, string Token);
}
