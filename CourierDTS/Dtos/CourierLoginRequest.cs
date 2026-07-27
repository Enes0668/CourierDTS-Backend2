namespace CourierDTS.Dtos
{
    // POST /api/courier/login
    public class CourierLoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}
