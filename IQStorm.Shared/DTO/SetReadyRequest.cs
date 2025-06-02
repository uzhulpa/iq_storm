namespace IQStorm.Shared.DTO
{
    public class SetReadyRequest
    {
        public Guid UserId { get; set; } = Guid.Empty;
        public Guid RoomId { get; set; } = Guid.Empty;
    }
}
