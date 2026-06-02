using IQStorm.Shared.Enums;

namespace IQStorm.Shared.Models
{
    public class Room
    {
        public Guid RoomId { get; set; } = Guid.NewGuid();
        public string RoomName { get; set; } = "ROOM_NAME";
        public int NumberOfQuestions { get; set; }
        public string? RoomPassword { get; set; } = "ROOM_PASSWORD";
        public List<RoomMember> Members { get; set; } = new();
        public Guid CurrentQuizGameId { get; set; } = Guid.Empty;
        public RoomStatus RoomStatus { get; set; } = RoomStatus.WaitingPlayers;
    }
}
