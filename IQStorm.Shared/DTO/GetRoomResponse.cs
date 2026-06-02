namespace IQStorm.Shared.DTO
{
    public class GetRoomResponse
    {
        public bool Success { get; set; } = false;
        public string RoomName { get; set; } = "ROOM_NAME";
        public int NumberOfQuestions { get; set; }
        public List<RoomPageMemberDTO> RoomMembers { get; set; } = new();
        public string? ErrorMessage { get; set; } = null;
    }
}