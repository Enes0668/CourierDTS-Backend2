namespace CourierDTS.Dtos
{
    // PUT /api/couriers/{id}
    public class UpdateCourierRequest
    {
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public char? Sex { get; set; }
        public DateOnly DateOfBirth { get; set; }
        public string Phone { get; set; } = string.Empty;
        public int? ActiveVehicleId { get; set; }
    }
}
