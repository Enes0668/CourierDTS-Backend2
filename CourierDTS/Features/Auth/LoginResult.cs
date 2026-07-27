namespace CourierDTS.Features.Auth
{
    // AdminLogin/CourierLogin handler'larının ortak dönüş şekli - controller
    // bunu role özgü alan adlarıyla (adminId/courierId) HTTP response'a çeviriyor.
    public record LoginResult(int UserId, string Username, string FullName, string Token);
}
