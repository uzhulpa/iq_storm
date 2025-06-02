namespace IQStorm.Shared.DTO
{
    public class SendChoiseAnswerRequest
    {
        public Guid UserId { get; set; } = Guid.Empty;
        public Guid RoomId { get; set; } = Guid.Empty;
        public int AnswerIndex { get; set; } = -1;
    }
}
