using IQStorm.Shared.Enums;

namespace IQStorm.Shared.DTO
{
    public class QuestionDTO
    {
        public Guid QuestionId { get; set; } = Guid.Empty;
        public string QuestionText { get; set; } = "QUESTION_TEXT";
        public string? ImageBase64 { get; set; } = null;
        public int TimeLeft { get; set; } = 30;
    }

    public class TextInputQuestionDTO : QuestionDTO
    {
    }

    public class MultipleChoiseQuestionDTO : QuestionDTO
    {
        public List<string> AnswerOptions { get; set; } = new();
    }




    /*public abstract class Question
    {
        public Guid QuestionId { get; set; } = Guid.NewGuid();
        public string QuestionText { get; set; } = "QUESTION_TEXT";
        public string? ImageBase64 { get; set; } = null;
        public QuestionType Type { get; set; } = QuestionType.MultipleChoice;
        public int SecondsPerQuestion { get; set; } = 30;
    }

    class MultipleChoiceQuestion : Question
    {
        List<string> AnswerOptions = new();
        int CorrectAnswerIndex = 0;
    }

    class TextInputQuestion : Question
    {
        string CorrectAnswer = "CORRECT_ANSWER";
    }*/
}
