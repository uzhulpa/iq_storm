using IQStorm.Server.Services;
using IQStorm.Shared.DTO;
using IQStorm.Shared.Enums;
using IQStorm.Shared.Models;

namespace IQStorm.Server.Managers
{
    public static class UserManager
    {
        private static readonly List<User> _users = DataStorageService.LoadUsers();

        //  зарегистрировать пользователя
        public static bool Register(string username, string password, out string errorMessage)
        {
            errorMessage = string.Empty;

            if (GetUserIdByUsername(username) != null)
            {
                errorMessage = "Пользователь уже существует";

                Logger.Log($"Попытка регистрации. \"{username}\" уже существует", LogType.Warning);

                return false;
            }

            if (!InputValidator.ValidateUsername(username, out string usernameMsg))
            {
                errorMessage = usernameMsg;

                Logger.Log($"Попытка регистрации. Никнейм для пользователя \"{username}\" не соответствует требованиям: {usernameMsg}", LogType.Warning);

                return false;
            }

            if (!InputValidator.ValidatePassword(password, out string passwordMsg))
            {
                errorMessage = passwordMsg;

                Logger.Log($"Попытка регистрации. Пароль для пользователя \"{username}\" не соответствует требованиям: {passwordMsg}", LogType.Warning);

                return false;
            }

            var salt = PasswordUtils.GenerateSalt();
            var passwordHash = PasswordUtils.HashPassword(password, salt);

            var User = new User
            {
                UserId = Guid.NewGuid(),
                UserName = username,
                PasswordSalt = salt,
                PasswordHash = passwordHash
            };

            _users.Add(User);
            DataStorageService.AddUser(User);

            Logger.Log($"Успешная регистрация нового пользователя \"{username}\" (UserId: {User.UserId})", LogType.Info);

            return true;
        }

        //  вход пользователя
        public static Guid? Login(string username, string password, out string errorMessage)
        {
            errorMessage = string.Empty;
            var userId = GetUserIdByUsername(username);

            if (!userId.HasValue)
            {
                Logger.Log($"Попытка входа. Пользователь \"{username}\" не найден", LogType.Warning);
                errorMessage = "Пользователь не найден";
                return null;
                //return new LoginResponse { Success = false, ErrorMessage = "Пользователь не найден" };
            }

            var user = GetUserByUserId(userId.Value);

            var hash = PasswordUtils.HashPassword(password, user.PasswordSalt.ToString());

            if (!PasswordUtils.VerifyPassword(password, user.PasswordSalt, user.PasswordHash))
            {
                Logger.Log($"Попытка входа. Неверный пароль для пользователя \"{username}\" (UserId: {user.UserId})", LogType.Warning);
                errorMessage = "Неверный пароль";
                return null;
            }

            if (SessionManager.GetAllSessions().Any(s => s.UserId == user.UserId))
            {
                Logger.Log($"Попытка входа. Пользователь {username} (UserId: {user.UserId}) уже имеет активную сессию", LogType.Warning);
                errorMessage = "Пользователь уже в системе";
                return null;
            }

            var session = SessionManager.CreateSession(user.UserId);

            Logger.Log($"Успешный вход пользователя {username} (UserId: {user.UserId}, SessionId: {session.SessionId})", LogType.Info);
            return user.UserId;
        }

        //  выход пользователя
        public static void Logout(Guid sessionId)
        {
            if (!SessionManager.GetUserIdBySessionId(sessionId).HasValue) return;
            var user = GetUserByUserId(SessionManager.GetUserIdBySessionId(sessionId).Value);
            SessionManager.RemoveSession(sessionId);

            if (user != null)
            {
                Logger.Log($"Пользователь {user.UserName} (UserId: {user.UserId}) вышел из системы. Сессия SessionId: {sessionId} закрыта", LogType.Info);
            }
        }

        //  проверить, в системе ли пользователь, по UserId
        public static bool IsLoggedIn(Guid? userId)
        {
            bool isLoggedIn = SessionManager.GetAllSessions().Any(s => s.UserId == userId);
            Logger.Log($"Проверка активности пользователя (UserId: {userId}). Результат: {(isLoggedIn ? "активен" : "не активен")}", LogType.Info);
            return isLoggedIn;
        }

        //  получить Id пользователя по username
        public static Guid? GetUserIdByUsername(string username)
        {
            var user = _users.FirstOrDefault(u => u.UserName == username);
            Logger.Log($"Поиск UserId по имени пользователя {username}. Результат: {(user != null ? $"найден (UserId: {user.UserId})" : "не найден")}", LogType.Info);
            return user?.UserId;
        }

        //  получить пользователя по username
        public static User? GetUserByUsername(string username)
        {
            var userId = GetUserIdByUsername(username);
            return GetUserByUserId(userId);
        }

        //  получить пользователя по userId
        public static User? GetUserByUserId(Guid? userId)
        {
            var user = _users.FirstOrDefault(u => u.UserId == userId);
            Logger.Log($"Поиск пользователя по UserId: {userId}. Результат: {(user != null ? $"найден (Username: {user.UserName})" : "не найден")}", LogType.Info);
            return user;
        }

        //  получить всех пользователей
        public static List<User> GetAllUsers()
        {
            Logger.Log($"Запрошен список пользователей. Найдено: {_users.Count}", LogType.Info);
            return _users.Select(u => u.Clone()).ToList();
        }
    }
}
