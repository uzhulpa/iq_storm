using IQStorm.Server.Services;
using IQStorm.Shared.Enums;
using IQStorm.Shared.Models;
using System.Collections.Concurrent;

namespace IQStorm.Server.Managers
{
    public static class SessionManager
    {
        //  sessionId -> session
        private readonly static ConcurrentDictionary<Guid, Session> _sessions = new();

        //  создать сессию по UserId
        public static Session CreateSession(Guid userId)
        {
            var user = UserManager.GetUserByUserId(userId);
            var sessionId = Guid.NewGuid();
            var session = new Session
            {
                SessionId = sessionId,
                UserId = userId,
            };

            _sessions[sessionId] = session;
            Logger.Log($"Создана новая сессия для пользователя \"{user.UserName}\" ({userId}), SessionId: {sessionId}", LogType.Info);

            return session;
        }

        //  проверить валидность сессии
        public static bool IsSessionValid(Guid sessionId)
        {
            var isValid = _sessions.ContainsKey(sessionId);
            Logger.Log($"Проверка сессии SessionId: {sessionId}. Результат: {(isValid ? "активна" : "не найдена или недействительна")}", LogType.Info);
            return isValid;
        }

        //  получить UserId по SessionId
        public static Guid? GetUserIdBySessionId(Guid sessionId)
        {
            if (_sessions.TryGetValue(sessionId, out var session))
            {
                Logger.Log($"По сессии SessionId: {sessionId} получен UserId: {session.UserId}", LogType.Info);
                return session.UserId;
            }
            Logger.Log($"Не удалось найти UserId для сессии SessionId: {sessionId}", LogType.Warning);
            return null;
        }

        //  получить username по sessionId
        public static string? GetUserNameBySessionId(Guid sessionId)
        {
            var userId = GetUserIdBySessionId(sessionId);
            if (userId == null)
            {
                Logger.Log($"Не удалось определить логин пользователя для сессии SessionId: {sessionId}", LogType.Warning);
                return null;
            }

            var user = UserManager.GetUserByUserId(userId.Value);
            Logger.Log($"По сессии SessionId: {sessionId} получен логин: {user.UserName} ({userId})", LogType.Info);
            return user.UserName;
        }

        //  получить SessionId по UserId
        public static Guid? GetSessionIdByUserId(Guid userId)
        {
            foreach (var session in _sessions.Values)
            {
                if (session.UserId == userId)
                {
                    Logger.Log($"Для пользователя {UserManager.GetUserByUserId(userId)?.UserName} ({userId}) найдена активная сессия SessionId: {session.SessionId}", LogType.Info);
                    return session.SessionId;
                }
            }

            Logger.Log($"Для пользователя (UserId: {userId}) активных сессий не найдено", LogType.Warning);
            return null;
        }

        //  закончить сессию по SessionId
        public static void RemoveSession(Guid sessionId)
        {
            if (_sessions.TryRemove(sessionId, out var session))
            {
                Logger.Log($"Сессия {sessionId} пользователя {session.UserId} успешно завершена", LogType.Info);

                // Дополнительная очистка
                var user = UserManager.GetUserByUserId(session.UserId);
                if (user != null)
                {
                    Logger.Log($"Пользователь {user.UserName} ({session.UserId}) вышел из системы", LogType.Info);
                }
            }
            else
            {
                Logger.Log($"Попытка завершить несуществующую сессию {sessionId}", LogType.Warning);
            }
        }

        //  получить все сессии
        public static List<Session> GetAllSessions()
        {
            Logger.Log($"Запрошен список активных сессий. Найдено: {_sessions.Count}", LogType.Info);
            return _sessions.Values.ToList();
        }

        public static bool HasActiveSession(Guid userId)
        {
            bool hasSession = _sessions.Values.Any(s => s.UserId == userId);
            Logger.Log($"Проверка активной сессии для пользователя {UserManager.GetUserByUserId(userId)?.UserName} ({userId}). Результат: {(hasSession ? "есть активная сессия" : "активных сессий нет")}", LogType.Info);
            return hasSession;
        }

        public static void CloseExistingSession(Guid userId)
        {
            var existingSession = _sessions.FirstOrDefault(s => s.Value.UserId == userId);
            if (existingSession.Key != Guid.Empty)
            {
                _sessions.TryRemove(existingSession.Key, out _);
                Logger.Log($"Закрыта предыдущая сессия SessionId: {existingSession.Key} пользователя {UserManager.GetUserByUserId(userId)?.UserName} ({userId})", LogType.Info);
            }
        }
    }
}
