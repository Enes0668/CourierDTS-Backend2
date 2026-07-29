using System.ComponentModel.DataAnnotations;

namespace CourierDTS.Dtos
{
    // POST /api/admins
    public class CreateAdminRequest
    {
        [Required]
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        [Required]
        public string Password { get; set; } = string.Empty;
    }
}
