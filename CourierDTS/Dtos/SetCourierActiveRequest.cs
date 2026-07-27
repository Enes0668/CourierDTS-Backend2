namespace CourierDTS.Dtos
{
    // PUT /api/courier/active - kurye kendi vardiya durumunu (online/offline) değiştirir.
    public class SetCourierActiveRequest
    {
        public int CourierId { get; set; }
        public bool IsActive { get; set; }
    }
}
