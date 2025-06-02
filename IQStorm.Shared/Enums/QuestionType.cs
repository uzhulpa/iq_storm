using System.Text.Json.Serialization;

namespace IQStorm.Shared.Enums
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum QuestionType
    {
        MultipleChoice,
        TextInput
    }
}
