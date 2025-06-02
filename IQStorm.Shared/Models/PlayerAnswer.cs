namespace IQStorm.Shared.Models
{
    public class PlayerAnswer
    {
        public Guid UserId { get; set; } = Guid.Empty;
        public Guid QuestionId { get; set; } = Guid.Empty;
        public object Answer { get; set; } = new();
        public bool IsCorrect { get; set; } = false;
    }
}
