namespace IQStorm.Shared.Models
{
    public class QuizGame
    {
        public Guid QuizGameId { get; set; } = Guid.NewGuid();
        public List<Question> Questions { get; set; } = new();
        public int CurrentQuestionIndex { get; set; } = -1;
        public bool IsFinished => CurrentQuestionIndex >= Questions.Count - 1;
        public Dictionary<Guid, List<PlayerAnswer>> Answers { get; } = new();
    }
}
