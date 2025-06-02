namespace IQStorm.Shared.DTO
{
    public class ExitRoomRequest
    {
        public Guid UserId { get; set; } = Guid.Empty;
        public Guid RoomId { get; set;} = Guid.Empty;
    }
}
