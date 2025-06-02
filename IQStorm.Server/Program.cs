using IQStorm.Server.Services;
using IQStorm.Shared.Enums;
using IQStorm.Shared.Models;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IQStorm.Server;

public class Program
{
    /*static void Main(string[] args)
    {
        var questions = new List<Question>
{
    new MultipleChoiseQuestion
    {
        QuestionId = Guid.NewGuid(),
        QuestionText = "Какая столица Франции?",
        Type = QuestionType.MultipleChoice,
        SecondsPerQuestion = 20,
        AnswerOptions = new List<string> { "Лондон", "Берлин", "Париж", "Мадрид" },
        CorrectAnswerIndex = 2
    },
    new MultipleChoiseQuestion
    {
        QuestionId = Guid.NewGuid(),
        QuestionText = "Сколько будет 2 + 2 * 2?",
        Type = QuestionType.MultipleChoice,
        SecondsPerQuestion = 15,
        AnswerOptions = new List<string> { "6", "8", "4", "10" },
        CorrectAnswerIndex = 0
    },
    new TextInputQuestion
    {
        QuestionId = Guid.NewGuid(),
        QuestionText = "Введите химическую формулу воды",
        Type = QuestionType.TextInput,
        SecondsPerQuestion = 30,
        CorrectAnswer = "H2O"
    },
    new MultipleChoiseQuestion
    {
        QuestionId = Guid.NewGuid(),
        QuestionText = "Какая планета самая большая в Солнечной системе?",
        Type = QuestionType.MultipleChoice,
        SecondsPerQuestion = 25,
        AnswerOptions = new List<string> { "Земля", "Марс", "Юпитер", "Сатурн" },
        CorrectAnswerIndex = 2
    },
    new TextInputQuestion
    {
        QuestionId = Guid.NewGuid(),
        QuestionText = "В каком году началась Вторая мировая война?",
        Type = QuestionType.TextInput,
        SecondsPerQuestion = 40,
        CorrectAnswer = "1939"
    },
    new MultipleChoiseQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какой из этих языков является строго типизированным?",
            Type = QuestionType.MultipleChoice,
            SecondsPerQuestion = 20,
            AnswerOptions = new List<string> { "JavaScript", "Python", "C#", "PHP" },
            CorrectAnswerIndex = 2
        },
        new TextInputQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Напишите расширение стандартного файла C#",
            Type = QuestionType.TextInput,
            SecondsPerQuestion = 25,
            CorrectAnswer = ".cs"
        },
        new MultipleChoiseQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Что означает аббревиатура OOP?",
            Type = QuestionType.MultipleChoice,
            SecondsPerQuestion = 30,
            AnswerOptions = new List<string> {
                "Объектно-ориентированное программирование",
                "Операционная система",
                "Открытое программное обеспечение",
                "Однопоточное приложение"
            },
            CorrectAnswerIndex = 0
        },
        new TextInputQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Как называется процесс перевода исходного кода в машинный?",
            Type = QuestionType.TextInput,
            SecondsPerQuestion = 35,
            CorrectAnswer = "компиляция"
        },
        new MultipleChoiseQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какой цикл в C# используется для перебора коллекций?",
            Type = QuestionType.MultipleChoice,
            SecondsPerQuestion = 20,
            AnswerOptions = new List<string> { "for", "while", "do while", "foreach" },
            CorrectAnswerIndex = 3
        },
        new MultipleChoiseQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какое значение по умолчанию у типа int в C#?",
            Type = QuestionType.MultipleChoice,
            SecondsPerQuestion = 15,
            AnswerOptions = new List<string> { "null", "1", "0", "-1" },
            CorrectAnswerIndex = 2
        },
        new TextInputQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Как называется принцип ООП, позволяющий скрывать детали реализации объекта?",
            Type = QuestionType.TextInput,
            SecondsPerQuestion = 40,
            CorrectAnswer = "инкапсуляция"
        }
};

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        DataStorageService.SaveQuestions(questions);
    }*/

    static async Task Main(string[] args)
    {
        var server = new Server();
        await server.Start();
    }
}