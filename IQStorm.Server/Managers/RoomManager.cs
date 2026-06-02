using IQStorm.Server.Services;
using IQStorm.Shared.DTO;
using IQStorm.Shared.Enums;
using IQStorm.Shared.Models;

namespace IQStorm.Server.Managers
{
    public class RoomManager
    {
        private static readonly List<Room> _rooms = new();
        private static readonly object _locker = new();

        //  создать комнату
        public static Room? CreateRoom(Guid creatorId, string roomName, int numberOfQuestions, string roomPassword, out string error)
        {
            error = string.Empty;

            var creator = UserManager.GetUserByUserId(creatorId);

            var hasCreatorActiveSession = SessionManager.HasActiveSession(creator.UserId);
            if (!hasCreatorActiveSession)
            {
                Logger.Log($"Создание комнаты \"{roomName}\" отклонено: у пользователя \"{creator.UserName}\" (UserId: {creator.UserId}) нет активной сессии", LogType.Warning);
                return null;
            }

            if (!InputValidator.ValidateRoomName(roomName, out string roomNameMsg))
            {
                error = roomNameMsg;

                Logger.Log($"Создание комнаты \"{roomName}\" отклонено, название комнаты не соответствует требованиям: {roomNameMsg}", LogType.Warning);
                
                return null;
            }

            var room = new Room
            {
                RoomId = Guid.NewGuid(),
                RoomName = roomName,
                NumberOfQuestions = numberOfQuestions,
                RoomPassword = string.IsNullOrEmpty(roomPassword) ? null : roomPassword,
                Members = new List<RoomMember>(),
                RoomStatus = RoomStatus.WaitingPlayers
            };

            room.Members.Add(new RoomMember { UserId = creatorId });

            lock (_locker)
            {
                //  если нельзя создавать комнаты с одинаковыми именами
                /*if (_rooms.Any(r => r.RoomName.Equals(roomName, StringComparison.OrdinalIgnoreCase)))
                {
                    error = $"Комната с именем \"{roomName}\" уже существует";
                    Logger.Log(error, LogType.Warning);
                    return null;
                }*/

                _rooms.Add(room);
            }

            Logger.Log($"Комната \"{room.RoomName}\" (RoomId: {room.RoomId}) создана пользователем \"{creator.UserName}\" (UserId: {creator.UserId})", LogType.Info);
            return room;
        }

        public static bool JoinRoom(Guid userId, Guid roomId, string? roomPassword, out string error)
        {
            error = string.Empty;

            var user = UserManager.GetUserByUserId(userId);
            var room = GetRoomByRoomId(roomId);

            if (room == null)
            {
                error = "Комната не существует.";
            }

            var hasUserActiveSession = SessionManager.HasActiveSession(user.UserId);
            if (!hasUserActiveSession)
            {
                Logger.Log($"Присоединение к комнате \"{room.RoomName}\" отклонено: у пользователя \"{user.UserName}\" (UserId: {user.UserId}) нет активной сессии", LogType.Warning);
                error = "Отсутствует активная сессия.";
            }

            if (room.RoomPassword != roomPassword)
            {
                Logger.Log($"Присоединение к комнате \"{room.RoomName}\" отклонено: введен неверный пароль", LogType.Warning);
                error = "Неверный пароль.";
            }

            if (room.RoomPassword == roomPassword)
            {
                var roomMember = new RoomMember
                {
                    UserId = userId
                };

                room.Members.Add(roomMember);

                return true;
            }

            return false;
        }

        public static bool SetReady(Guid userId, Guid roomId, out string error)
        {
            error = string.Empty;
            var roomMembers = GetRoomMembersByRoomId(roomId);

            foreach (var roomMember in roomMembers)
            {
                if (roomMember.UserId == userId)
                {
                    roomMember.IsReady = !roomMember.IsReady;
                    break;
                }
            }

            TryStartQuiz(roomId, out string error1);

            if (error1 != null)
            { 
                error = error1;
            }

            return true;
        }

        public static bool ExitRoom(Guid userId, Guid roomId, out string error)
        {
            error = string.Empty;

            var room = GetRoomByRoomId(roomId);

            var roomMembers = GetRoomMembersByRoomId(roomId);

            foreach (var roomMember in roomMembers)
            {
                if (roomMember.UserId == userId)
                {
                    roomMembers.Remove(roomMember);
                    break;
                }
            }

            room.Members = roomMembers;

            return true;
        }

        public static bool TryStartQuiz(Guid roomId, out string error)
        {
            error = string.Empty;

            var roomMembers = RoomManager.GetRoomMembersByRoomId(roomId);

            var numberOfQuestions = RoomManager.GetRoomByRoomId(roomId).NumberOfQuestions;

            bool isReady = true;

            foreach (var roomMember in roomMembers)
            {
                if (!roomMember.IsReady)
                {
                    error = "Не все участники готовы";
                    isReady = false;
                    break;
                }
            }

            if (!isReady)
            {
                return false;
            }

            var quizGameId = QuizManager.CreateQuizGame(numberOfQuestions);

            if (!quizGameId.HasValue)
            {
                error = "Не удалось начать квиз";
                return false;
            }

            var room = RoomManager.GetRoomByRoomId(roomId);

            room.CurrentQuizGameId = quizGameId.Value;
            room.RoomStatus = RoomStatus.InGame;

            Logger.Log($"Начат квиз в \"{room.RoomName}\" (RoomId: {roomId})", LogType.Info);

            return true;
        }

        public static bool DeleteRoom(Guid roomId)
        {
            var room = GetRoomByRoomId(roomId);

            if (room.Members.Count > 0)
            {
                return false;
            }

            Logger.Log($"Комната \"{room.RoomName}\" автоматически удалена (пустая)", LogType.Info);
            _rooms.Remove(room);

            return true;
        }

        public static bool RemoveUserFromRoom(Guid userId, Guid roomId)
        {
            var room = GetRoomByRoomId(roomId);
            if (room == null) return false;

            var member = room.Members.FirstOrDefault(m => m.UserId == userId);
            if (member == null) return false;

            room.Members.Remove(member);
            Logger.Log($"Пользователь {userId} удален из комнаты {roomId}", LogType.Info);

            // Если комната пуста - удаляем её
            if (room.Members.Count == 0)
            {
                _rooms.RemoveAll(r => r.RoomId == roomId);
                Logger.Log($"Комната {roomId} удалена, так как в ней не осталось участников", LogType.Info);
            }

            return true;
        }

        public static Room? GetRoomByUserId(Guid userId)
        {
            return _rooms.FirstOrDefault(r => r.Members.Any(m => m.UserId == userId));
        }

        public static Room? GetRoomByRoomId(Guid roomId)
        {
            foreach (var room in _rooms)
            {
                if (room.RoomId == roomId)
                {
                    return room;
                }
            }

            return null;
        }

        public static List<RoomMember> GetRoomMembersByRoomId(Guid roomId)
        {
            List<RoomMember> roomMembers = new();

            var room = GetRoomByRoomId(roomId);

            if (room == null)
            {
                return roomMembers;
            }

            foreach (var member in room.Members)
            {
                roomMembers.Add(member);
            }

            return roomMembers;
        }

        public static List<User> GetUsersByRoomId(Guid roomId)
        {
            List<User> users = new();

            var roomMembers = GetRoomMembersByRoomId(roomId);

            foreach (var roomMember in roomMembers)
            {
                var user = UserManager.GetUserByUserId(roomMember.UserId);

                users.Add(user);
            }

            return users;
        }

        public static List<Room> GetAllRooms()
        {
            Logger.Log($"Запрошен список всех комнат. Найдено: {_rooms.Count}", LogType.Info);
            return _rooms;
        }

        public static List<Room> GetWaitingPlayersRooms()
        {
            List<Room> waitingPlayersRooms = new();

            foreach (var room in _rooms)
            {
                if (room.RoomStatus == RoomStatus.WaitingPlayers)
                {
                    waitingPlayersRooms.Add(room);
                }
            }

            Logger.Log($"Запрошен список доступных для входа комнат. Найдено: {waitingPlayersRooms.Count}", LogType.Info);

            return waitingPlayersRooms;
        }

        public static List<User> GetUsersWithoutRooms()
        {
            List<User> users = UserManager.GetAllUsers();

            var usersCount = users.Count;

            for (int i = 0; i < usersCount; i++)
            {
                if (IsUserInAnyRoom(users[i].UserId))
                {
                    users.Remove(users[i]);
                    i--;
                    usersCount--;
                }
            }

            foreach (var user in users)
            {
                if (IsUserInAnyRoom(user.UserId))
                {
                    users.Remove(user);
                }
            }

            return users;
        }

        public static bool IsUserInAnyRoom(Guid userId)
        {
            foreach (var room in _rooms)
            {
                foreach (var member in room.Members)
                {
                    if (member.UserId == userId) return true;
                }
            }

            return false;
        }
    }
}
