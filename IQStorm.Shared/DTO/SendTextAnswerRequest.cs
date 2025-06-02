namespace IQStorm.Shared.DTO
{
    public class SendTextAnswerRequest
    {
        public Guid UserId { get; set; } = Guid.Empty;
        public Guid RoomId { get; set; } = Guid.Empty;
        public string UserAnswer { get; set; } = string.Empty;
    }
}
