using IQStorm.Shared.Enums;
using IQStorm.Shared.Models;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IQStorm.Server.Services
{
    public static class DataStorageService
    {
        private static readonly string _usersFile = "Data/users.json";
        private static readonly string _questionsFile = "Data/questions.json";

        //  загрузить пользователей из users.json
        public static List<User> LoadUsers()
        {
            try
            {
                if (!File.Exists(_usersFile))
                {
                    File.WriteAllText(_usersFile, "[]");

                    Logger.Log($"Файл \"{_usersFile}\" для загрузки пользователей не найден", LogType.Warning);

                    return new List<User>();
                }

                var fileInfo = new FileInfo(_usersFile);
                if (fileInfo.Length == 0)
                {
                    Logger.Log($"Файл \"{_usersFile}\" пуст. Возвращён пустой список пользователей", LogType.Warning);
                    return new List<User>();
                }

                var json = File.ReadAllText(_usersFile);
                var users = JsonSerializer.Deserialize<List<User>>(json) ?? new List<User>();

                Logger.Log($"Пользователи (количество: {users.Count}) загружены из файла \"{_usersFile}\"", LogType.Info);

                return users;
            }
            catch (Exception ex)
            {
                Logger.Log($"Ошибка загрузки пользователей: {ex.Message}", LogType.Error);

                return new List<User>();
            }
        }

        //  сохранить пользователей users в users.json
        public static void SaveUsers(List<User> users)
        {
            try
            {
                var json = JsonSerializer.Serialize(users, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_usersFile, json);

                Logger.Log($"Пользователи (количество: {users.Count}) сохранены в файл \"{_usersFile}\"", LogType.Info);
            }
            catch (Exception ex)
            {
                Logger.Log($"Ошибка сохранения пользователей: {ex.Message}", LogType.Error);
            }
        }

        //  добавить пользователя newUser в users.json
        public static void AddUser(User newUser)
        {
            var users = LoadUsers();

            users.Add(newUser);
            Logger.Log($"Пользователь \"{newUser.UserName}\" (UserId: {newUser.UserId}) добавлен в список пользователей", LogType.Info);

            SaveUsers(users);
        }

        //  удалить пользователя по userId из users.json
        public static void RemoveUser(Guid userId)
        {
            var users = LoadUsers();

            var removed = users.RemoveAll(user => user.UserId == userId);

            if (removed > 0)
            {
                Logger.Log($"Пользователь УЗНАТЬИМЯ (UserId: {userId}) удален из списка пользователей", LogType.Info);
                SaveUsers(users);
            }
            else
            {
                Logger.Log($"Пользователь (UserId: {userId}) не найден для удаления из списка пользователей", LogType.Warning);
            }
        }

        //  загрузить вопросы из questions.json
        public static List<Question> LoadQuestions()
        {
            try
            {
                if (!File.Exists(_questionsFile))
                {
                    File.WriteAllText(_questionsFile, "[]");
                    Logger.Log($"Файл \"{_questionsFile}\" для загрузки вопросов не найден", LogType.Warning);
                    return new List<Question>();
                }

                var fileInfo = new FileInfo(_questionsFile);
                if (fileInfo.Length == 0)
                {
                    Logger.Log($"Файл \"{_questionsFile}\" пуст. Возвращён пустой список вопросов", LogType.Warning);
                    return new List<Question>();
                }

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    WriteIndented = true,
                    Converters = { new JsonStringEnumConverter() } // Добавляем конвертер для enum
                };

                var json = File.ReadAllText(_questionsFile);
                var questions = JsonSerializer.Deserialize<List<Question>>(json, options) ?? new List<Question>();

                Logger.Log($"Вопросы (количество: {questions.Count}) загружены из файла \"{_questionsFile}\"", LogType.Info);
                return questions;
            }
            catch (Exception ex)
            {
                Logger.Log($"Ошибка загрузки вопросов: {ex.Message}", LogType.Error);
                return new List<Question>();
            }
        }

        //  сохранить вопросы questions в questions.json
        public static void SaveQuestions(List<Question> questions)
        {
            try
            {
                var json = JsonSerializer.Serialize(questions, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_questionsFile, json);

                Logger.Log($"Вопросы (количество: {questions.Count}) сохранены в файл \"{_questionsFile}\"", LogType.Info);
            }
            catch (Exception ex)
            {
                Logger.Log($"Ошибка сохранения вопросов: {ex.Message}", LogType.Error);
            }
        }
    }
}
