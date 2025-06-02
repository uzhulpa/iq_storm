namespace IQStorm.Shared.DTO
{
    public class CreateRoomResponse
    {
        public Guid RoomId { get; set; } = Guid.Empty;
        public bool Success { get; set; } = false;
        public string? ErrorMessage { get; set; } = null;
    }
}
