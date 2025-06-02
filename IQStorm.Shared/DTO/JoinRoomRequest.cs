namespace IQStorm.Shared.DTO
{
    public class JoinRoomRequest
    {
        public Guid UserId { get; set; } = Guid.Empty;
        public Guid RoomId { get; set; } = Guid.Empty;
        public string? RoomPassword { get; set; } = null;
    }
}
