using System.ComponentModel.DataAnnotations;

namespace CourierDTS.Dtos
{
    // PUT /api/admins/{id}
    public class UpdateAdminRequest
    {
        [Required]
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
    }
}
