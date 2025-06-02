namespace IQStorm.Shared.DTO
{
    public class GetRoomsResponse
    {
        public bool Success { get; set; } = false;
        public List<MainPageRoomDTO> RoomsList { get; set; } = new();
        public string? ErrorMessage { get; set; } = null;
    }
}
