namespace IQStorm.Shared.DTO
{
    public class CreateRoomRequest
    {
        public Guid CreatorId { get; set; } = Guid.Empty;
        public string RoomName { get; set; } = string.Empty;
        public int NumberOfQuestions { get; set; }
        public string Password { get; set; } = string.Empty;
    }
}
