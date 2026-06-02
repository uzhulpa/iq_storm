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
        },
        new MultipleChoiseQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какой протокол обеспечивает надежную доставку данных с установкой соединения?",
            Type = QuestionType.MultipleChoice,
            SecondsPerQuestion = 15,
            AnswerOptions = new List<string> { "TCP", "UDP", "ICMP", "DHCP" },
            CorrectAnswerIndex = 0
        },
        new MultipleChoiseQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какой уровень модели OSI отвечает за маршрутизацию пакетов между сетями?",
            Type = QuestionType.MultipleChoice,
            SecondsPerQuestion = 15,
            AnswerOptions = new List<string> { "Физический", "Канальный", "Сетевой", "Транспортный" },
            CorrectAnswerIndex = 4
        },
        new MultipleChoiseQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какой протокол используется для преобразования доменных имен в IP-адреса?",
            Type = QuestionType.MultipleChoice,
            SecondsPerQuestion = 15,
            AnswerOptions = new List<string> { "SMTP", "DNS", "HTTP", "FTP" },
            CorrectAnswerIndex = 1
        },
        new MultipleChoiseQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какой принцип ООП позволяет классу наследовать свойства и методы другого класса?",
            Type = QuestionType.MultipleChoice,
            SecondsPerQuestion = 15,
            AnswerOptions = new List<string> { "Полиморфизм", "Инкапсуляция", "Абстракция", "Наследование" },
            CorrectAnswerIndex = 3
        },
        new MultipleChoiseQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какой цветовой модели НЕТ в компьютерной графике?",
            Type = QuestionType.MultipleChoice,
            SecondsPerQuestion = 15,
            AnswerOptions = new List<string> { "RGB", "RYB", "HSV", "CMYK" },
            CorrectAnswerIndex = 1
        },
        new MultipleChoiseQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какой формат изображения поддерживает прозрачность (альфа-канал)?",
            Type = QuestionType.MultipleChoice,
            SecondsPerQuestion = 15,
            AnswerOptions = new List<string> { "GIF (1-битная прозрачность)", "JPEG", "PNG", "BMP" },
            CorrectAnswerIndex = 2
        },
        new MultipleChoiseQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какой модификатор доступа в C# делает член класса доступным только внутри сборки?",
            Type = QuestionType.MultipleChoice,
            SecondsPerQuestion = 15,
            AnswerOptions = new List<string> { "internal", "public", "private", "protected" },
            CorrectAnswerIndex = 0
        },
        new MultipleChoiseQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Что такое \"полиморфизм\" в ООП?",
            Type = QuestionType.MultipleChoice,
            SecondsPerQuestion = 15,
            AnswerOptions = new List<string> { "Наследование свойств базового класса", "Инкапсуляция данных", "Сокрытие реализации", "Разное поведение объектов" },
            CorrectAnswerIndex = 3
        },
        new TextInputQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какой стандартный порт используется для HTTP-соединений?",
            Type = QuestionType.TextInput,
            SecondsPerQuestion = 20,
            CorrectAnswer = "80"
        },
        new TextInputQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Как называется протокол, используемый для динамического назначения IP-адресов в сети?",
            Type = QuestionType.TextInput,
            SecondsPerQuestion = 30,
            CorrectAnswer = "DHCP"
        },
        new TextInputQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какой ключевое слово в C# используется для создания класса, который нельзя наследовать?",
            Type = QuestionType.TextInput,
            SecondsPerQuestion = 30,
            CorrectAnswer = "sealed"
        },
        new TextInputQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какой метод в C# является точкой входа в программу?",
            Type = QuestionType.TextInput,
            SecondsPerQuestion = 20,
            CorrectAnswer = "Main"
        },
        new TextInputQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какой формат данных чаще всего используется для передачи структурированной информации в веб-API?",
            Type = QuestionType.TextInput,
            SecondsPerQuestion = 30,
            CorrectAnswer = "JSON"
        },
        new TextInputQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какой формат изображения использует сжатие с потерями?",
            Type = QuestionType.TextInput,
            SecondsPerQuestion = 30,
            CorrectAnswer = "JPEG"
        },
        new TextInputQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какой паттерн проектирования (англ.) гарантирует, что у класса есть только один экземпляр?",
            Type = QuestionType.TextInput,
            SecondsPerQuestion = 30,
            CorrectAnswer = "Singleton"
        },
        new TextInputQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Как называется минимальный элемент растрового изображения?",
            Type = QuestionType.TextInput,
            SecondsPerQuestion = 15,
            CorrectAnswer = "Пиксель"
        },
        new TextInputQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Как называются линии (мн. ч.), из которых состоят векторные изображения?",
            Type = QuestionType.TextInput,
            SecondsPerQuestion = 25,
            CorrectAnswer = "Сплайны"
        },
        new TextInputQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какой формат векторной графики самый распространенный?",
            Type = QuestionType.TextInput,
            SecondsPerQuestion = 30,
            CorrectAnswer = "SVG"
        },
        new TextInputQuestion
        {
            QuestionId = Guid.NewGuid(),
            QuestionText = "Какая цветовая модель используется в мониторах?",
            Type = QuestionType.TextInput,
            SecondsPerQuestion = 25,
            CorrectAnswer = "RGB"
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