using IQStorm.Shared.Enums;
using System.Text.Json.Serialization;

namespace IQStorm.Shared.Models
{
    [JsonDerivedType(typeof(MultipleChoiseQuestion), typeDiscriminator: "multipleChoice")]
    [JsonDerivedType(typeof(TextInputQuestion), typeDiscriminator: "textInput")]
    public abstract class Question
    {
        public Guid QuestionId { get; set; } = Guid.NewGuid();
        public string QuestionText { get; set; } = "QUESTION_TEXT";
        public string? ImageBase64 { get; set; } = null;
        public QuestionType Type { get; set; } = QuestionType.MultipleChoice;
        public int SecondsPerQuestion { get; set; } = 30;
    }

    public class MultipleChoiseQuestion : Question
    {
        public List<string> AnswerOptions { get; set; } = new();
        public int CorrectAnswerIndex { get; set; } = 0;
    }

    public class TextInputQuestion : Question
    {
        public string CorrectAnswer { get; set; } = "CORRECT_ANSWER";
    }
}
