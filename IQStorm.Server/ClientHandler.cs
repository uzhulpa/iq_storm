using IQStorm.Server.Managers;
using IQStorm.Server.Services;
using IQStorm.Shared.DTO;
using IQStorm.Shared.Enums;
using IQStorm.Shared.Messages;
using IQStorm.Shared.Models;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace IQStorm.Server
{
    public class ClientHandler
    {
        private readonly TcpClient _tcpClient;
        private readonly NetworkStream _stream;
        private readonly byte[] _buffer = new byte[4096];

        private static readonly Dictionary<Guid, ClientHandler> _handlersByUserId = new(); //  userId -> handler
        private static readonly object _locker = new();

        private Guid? _currentUserId;

        public ClientHandler(TcpClient tcpClient)
        {
            _tcpClient = tcpClient;
            _stream = tcpClient.GetStream();
        }

        public async Task HandleAsync()
        {
            Logger.Log($"Начата обработка клиента {_tcpClient.Client.RemoteEndPoint}", LogType.Info);

            try
            {
                while (_tcpClient.Connected)
                {
                    int byteCount = await _stream.ReadAsync(_buffer, 0, _buffer.Length);
                    if (byteCount == 0)
                        break;

                    string json = Encoding.UTF8.GetString(_buffer, 0, byteCount);
                    var clientMessage = JsonSerializer.Deserialize<ClientMessage>(json);

                    if (clientMessage == null)
                    {
                        await SendError("Неверный формат сообщения.");
                        continue;
                    }

                    Logger.Log($"Получено сообщение типа {clientMessage.MessageType}", LogType.Info);
                    await HandleClientMessage(clientMessage);
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"Ошибка при обработке клиента: {ex.Message}", LogType.Error);
            }
            finally
            {
                CleanupClientResources();
            }
        }

        private void CleanupClientResources()
        {
            try
            {
                if (_currentUserId.HasValue)
                {
                    var sessionId = SessionManager.GetSessionIdByUserId(_currentUserId.Value);
                    if (sessionId.HasValue)
                    {
                        SessionManager.RemoveSession(sessionId.Value);
                        Logger.Log($"Удалена сессия {sessionId} для пользователя {_currentUserId}", LogType.Info);
                    }

                    var room = RoomManager.GetRoomByUserId(_currentUserId.Value);
                    if (room != null)
                    {   
                        RoomManager.RemoveUserFromRoom(_currentUserId.Value, room.RoomId);
                        Logger.Log($"Пользователь {_currentUserId} удален из комнаты {room.RoomId}", LogType.Info);
                    }
                }

                _stream?.Close();
                _tcpClient?.Close();

                Logger.Log($"Клиент {_tcpClient?.Client?.RemoteEndPoint} отключился", LogType.Info);
            }
            catch (Exception ex)
            {
                Logger.Log($"Ошибка при очистке ресурсов клиента: {ex.Message}", LogType.Error);
            }
        }

        private async Task HandleClientMessage(ClientMessage message)
        {
            switch (message.MessageType)
            {
                case MessageType.Register:
                    await HandleRegisterUser(message);
                    break;

                case MessageType.Login:
                    await HandleLogin(message);
                    break;

                case MessageType.GetRooms:
                    await HandleGetRooms(message);
                    break;

                case MessageType.GetRoom:
                    await HandleGetRoom(message);
                    break;

                case MessageType.CreateRoom:
                    await HandleCreateRoom(message);
                    break;

                case MessageType.JoinRoom:
                    await HandleJoinRoom(message);
                    break;

                case MessageType.SetReady:
                    await HandleSetReady(message);
                    break;

                case MessageType.ExitRoom:
                    await HandleExitRoom(message);
                    break;

                case MessageType.ChoiseAnswer:
                    await HandleChoiseAnswer(message);
                    break;

                case MessageType.TextAnswer:
                    await HandleTextAnswer(message);
                    break;

                case MessageType.GetResults:
                    await HandleGetResults(message);
                    break;

                default:
                    //await SendError("Неизвестный тип сообщения.");
                    break;
            }
        }

        // обработка попытки регистрации пользователя
        private async Task HandleRegisterUser(ClientMessage message)
        {
            RegisterResponse registerResponse;

            var registerRequest = JsonSerializer.Deserialize<RegisterRequest>(message.PayloadJson);

            if (registerRequest == null)
            {
                registerResponse = new RegisterResponse
                {
                    Success = false,
                    ErrorMessage = "Некорректные данные для регистрации"
                };
            }

            else
            {
                var success = UserManager.Register(registerRequest.UserName, registerRequest.Password, out string errorMessage);

                registerResponse = new RegisterResponse
                {
                    Success = success,
                    ErrorMessage = (success ? null : errorMessage)
                };
            }

            await SendMessage<RegisterResponse>(MessageType.Register, registerResponse);
        }

        // обработка попытки входа в аккаунт
        private async Task HandleLogin(ClientMessage message)
        {
            LoginResponse loginResponse;

            var loginRequest = JsonSerializer.Deserialize<LoginRequest>(message.PayloadJson);

            if (loginRequest == null)
            {
                loginResponse = new LoginResponse
                {
                    UserId = null,
                    Success = false,
                    ErrorMessage = "Некорректные данные для входа"
                };
            }

            else
            {
                Guid? userId = UserManager.Login(loginRequest.UserName, loginRequest.Password, out string errorMessage);

                loginResponse = new LoginResponse
                {
                    UserId = userId,
                    Success = (userId.HasValue ? true : false),
                    ErrorMessage = errorMessage
                };

                _handlersByUserId[userId.Value] = this;
                _currentUserId = userId.Value;
            }

            await SendMessage<LoginResponse>(MessageType.Login, loginResponse);
        }

        private async Task HandleGetRooms(ClientMessage message)
        {
            GetRoomsResponse getRoomsResponse;

            var waitingPlayersRooms = RoomManager.GetWaitingPlayersRooms();

            var roomsDTO = ConvertRoomsToDTO(waitingPlayersRooms);

            getRoomsResponse = new GetRoomsResponse
            {
                Success = true,
                RoomsList = roomsDTO
            };

            await SendMessage<GetRoomsResponse>(MessageType.GetRooms, getRoomsResponse);
        }

        private async Task HandleGetRoom(ClientMessage message)
        {
            GetRoomResponse getRoomResponse;

            var getRoomRequest = JsonSerializer.Deserialize<GetRoomRequest>(message.PayloadJson);

            if (getRoomRequest == null)
            {
                getRoomResponse = new GetRoomResponse
                {
                    Success = false,
                    RoomName = string.Empty,
                    RoomMembers = new List<RoomPageMemberDTO>(),
                    ErrorMessage = "Некорректные данные для обновления"
                };
            }

            var room = RoomManager.GetRoomByRoomId(getRoomRequest.RoomId);

            if (room == null)
            {
                getRoomResponse = new GetRoomResponse
                {
                    Success = false,
                    RoomName = string.Empty,
                    RoomMembers = new List<RoomPageMemberDTO>(),
                    ErrorMessage = "Не удалось найти комнату"
                };
            }

            var roomMembers = RoomManager.GetRoomMembersByRoomId(getRoomRequest.RoomId);

            var roomMembersDTO = ConvertRoomMembersToDTO(roomMembers);

            getRoomResponse = new GetRoomResponse
            {
                Success = true,
                RoomName = room.RoomName,
                RoomMembers = roomMembersDTO,
                ErrorMessage = null
            };

            await SendMessage<GetRoomResponse>(MessageType.GetRoom, getRoomResponse);
        }

        private async Task HandleCreateRoom(ClientMessage message)
        {
            CreateRoomResponse createRoomResponse;

            var createRoomRequest = JsonSerializer.Deserialize<CreateRoomRequest>(message.PayloadJson);

            if (createRoomRequest == null)
            {
                createRoomResponse = new CreateRoomResponse
                {
                    Success = false,
                    ErrorMessage = "Некорректные данные для создания комнаты."
                };
            }

            else
            {
                var room = RoomManager.CreateRoom(createRoomRequest.CreatorId, createRoomRequest.RoomName, createRoomRequest.Password, out string error);

                if (room == null)
                {
                    createRoomResponse = new CreateRoomResponse
                    {
                        Success = false,
                        ErrorMessage = error
                    };
                }
                else
                {
                    createRoomResponse = new CreateRoomResponse
                    {
                        RoomId = room.RoomId,
                        Success = true,
                        ErrorMessage = string.Empty
                    };
                }

                await SendMessage<CreateRoomResponse>(MessageType.CreateRoom, createRoomResponse);
                await NotifyAboutRoomsListChange();
            }
        }

        private async Task HandleJoinRoom(ClientMessage message)
        {
            JoinRoomResponse joinRoomResponse;

            var joinRoomRequest = JsonSerializer.Deserialize<JoinRoomRequest>(message.PayloadJson);

            if (joinRoomRequest == null)
            {
                joinRoomResponse = new JoinRoomResponse
                {
                    Success = false,
                    ErrorMessage = "Некорректные данные для присоединения к комнате."
                };
            }

            else
            {
                var success = RoomManager.JoinRoom(joinRoomRequest.UserId, joinRoomRequest.RoomId, joinRoomRequest.RoomPassword, out string error);

                joinRoomResponse = new JoinRoomResponse
                {
                    Success = success,
                    ErrorMessage = (success ? string.Empty : error)
                };

                await SendMessage<JoinRoomResponse>(MessageType.JoinRoom, joinRoomResponse);
                await NotifyAboutRoomChange(joinRoomRequest.RoomId);
                await NotifyAboutRoomsListChange();
            }
        }

        private async Task HandleSetReady(ClientMessage message)
        {
            SetReadyResponse setReadyResponse;

            var setReadyRequest = JsonSerializer.Deserialize<SetReadyRequest>(message.PayloadJson);

            if (setReadyRequest == null)
            {
                setReadyResponse = new SetReadyResponse
                {
                    Success = false,
                    ErrorMessage = "Некорректные данные для подтверждения готовности."
                };
            }

            else
            {
                var success = RoomManager.SetReady(setReadyRequest.UserId, setReadyRequest.RoomId, out string error);

                setReadyResponse = new SetReadyResponse
                {
                    Success = success,
                    ErrorMessage = (success ? string.Empty : error)
                };

                await SendMessage<SetReadyResponse>(MessageType.SetReady, setReadyResponse);
                await NotifyAboutRoomChange(setReadyRequest.RoomId);

                if (RoomManager.GetRoomByRoomId(setReadyRequest.RoomId).RoomStatus == RoomStatus.InGame)
                {
                    await NotifyAboutRoomsListChange();
                    SendFirstQuestion(setReadyRequest.RoomId);
                }
            }
        }

        private async Task HandleChoiseAnswer(ClientMessage message)
        {
            SendChoiseAnswerResponse sendChoiseAnswerResponse;

            var sendChoiseRequest = JsonSerializer.Deserialize<SendChoiseAnswerRequest>(message.PayloadJson);

            if (sendChoiseRequest == null)
            {
                sendChoiseAnswerResponse = new SendChoiseAnswerResponse
                {
                    Success = false,
                    ErrorMessage = "Некорректные данные для подтверждения готовности."
                };
            }

            else
            {
                var room = RoomManager.GetRoomByRoomId(sendChoiseRequest.RoomId);

                if (room?.RoomStatus != RoomStatus.InGame)
                {
                    sendChoiseAnswerResponse = new SendChoiseAnswerResponse
                    {
                        Success = false,
                        ErrorMessage = "Игра не активна"
                    };
                }

                // Обрабатываем ответ
                bool isCorrect;
                string error;
                bool success = QuizManager.ProcessChoiseAnswer(
                    room.CurrentQuizGameId,
                    sendChoiseRequest.UserId,
                    sendChoiseRequest.AnswerIndex,
                    out isCorrect,
                    out error);

                // Обновляем счет пользователя
                if (success && isCorrect)
                {
                    var member = room.Members.FirstOrDefault(m => m.UserId == sendChoiseRequest.UserId);
                    if (member != null)
                    {
                        member.Score = QuizManager.CalculateUserScore(room.CurrentQuizGameId, sendChoiseRequest.UserId);
                    }
                }

                sendChoiseAnswerResponse = new SendChoiseAnswerResponse
                {
                    Success = true,
                    ErrorMessage = string.Empty
                };
            }
        }

        private async Task HandleTextAnswer(ClientMessage message)
        {
            SendTextAnswerResponse sendTextAnswerResponse;

            var sendTextRequest = JsonSerializer.Deserialize<SendTextAnswerRequest>(message.PayloadJson);

            if (sendTextRequest == null)
            {
                sendTextAnswerResponse = new SendTextAnswerResponse
                {
                    Success = false,
                    ErrorMessage = "Некорректные данные для подтверждения готовности."
                };
            }

            else
            {
                var room = RoomManager.GetRoomByRoomId(sendTextRequest.RoomId);

                if (room?.RoomStatus != RoomStatus.InGame)
                {
                    sendTextAnswerResponse = new SendTextAnswerResponse
                    {
                        Success = false,
                        ErrorMessage = "Игра не активна"
                    };
                }

                bool isCorrect;
                string error;
                bool success = QuizManager.ProcessTextAnswer(
                    room.CurrentQuizGameId,
                    sendTextRequest.UserId,
                    sendTextRequest.UserAnswer,
                    out isCorrect,
                    out error);

                // Обновляем счет пользователя
                if (success && isCorrect)
                {
                    var member = room.Members.FirstOrDefault(m => m.UserId == sendTextRequest.UserId);
                    if (member != null)
                    {
                        member.Score = QuizManager.CalculateUserScore(room.CurrentQuizGameId, sendTextRequest.UserId);
                    }
                }

                sendTextAnswerResponse = new SendTextAnswerResponse
                {
                    Success = true,
                    ErrorMessage = string.Empty
                };
            }
        }

        private async Task HandleGetResults(ClientMessage message)
        {
            GetResultsResponse getResultsResponse;

            var getResultsRequest = JsonSerializer.Deserialize<GetResultsRequest>(message.PayloadJson);

            if (getResultsRequest != null)
            {
                getResultsResponse = new GetResultsResponse
                {
                    Success = false,
                    RoomName = string.Empty,
                    RoomMembers = new List<ResultsPageMemberDTO>(),
                    ErrorMessage = "Некорректные данные для обновления"
                };
            }

            var room = RoomManager.GetRoomByRoomId(getResultsRequest.RoomId);

            if (room == null)
            {
                getResultsResponse = new GetResultsResponse
                {
                    Success = false,
                    RoomName = string.Empty,
                    RoomMembers = new List<ResultsPageMemberDTO>(),
                    ErrorMessage = "Не удалось найти комнату"
                };
            }

            var roomMembers = RoomManager.GetRoomMembersByRoomId(getResultsRequest.RoomId);

            var roomMembersDTO = ConvertRoomMembersToResultsDTO(roomMembers);

            getResultsResponse = new GetResultsResponse
            {
                Success = true,
                RoomName = room.RoomName,
                RoomMembers = roomMembersDTO,
                ErrorMessage = null
            };

            await SendMessage<GetResultsResponse>(MessageType.GetResults, getResultsResponse);
        }

        private async Task SendFirstQuestion(Guid roomId)
        {
            var room = RoomManager.GetRoomByRoomId(roomId);
            if (room == null) return;

            // Запускаем цикл вопросов
            await ProcessQuizQuestions(roomId);
        }

        private async Task ProcessQuizQuestions(Guid roomId)
        {
            var room = RoomManager.GetRoomByRoomId(roomId);
            if (room == null) return;

            var usersListToNotify = RoomManager.GetUsersByRoomId(roomId);
            var quizGame = QuizManager.GetQuizGameByQuizGameId(room.CurrentQuizGameId);

            if (quizGame == null) return;

            while (true)
            {
                var question = QuizManager.PeekNextQuestion(room.CurrentQuizGameId, out string err);
                if (question == null) break;

                await SendQuestion(roomId, question);

                await StartQuestionTimerWithUpdates(roomId, question.SecondsPerQuestion);

                QuizManager.MoveToNextQuestion(room.CurrentQuizGameId);
            }

            await NotifyUsersInList(usersListToNotify, MessageType.QuizFinished, new QuizFinishDTO { Success = true });
        }

        private async Task SendQuestion(Guid roomId, Question question)
        {
            var usersListToNotify = RoomManager.GetUsersByRoomId(roomId);

            switch (question.Type)
            {
                case QuestionType.MultipleChoice:
                    var mcDto = GetMultipleChoiseQuestionDTO(question as MultipleChoiseQuestion);
                    mcDto.TimeLeft = question.SecondsPerQuestion;
                    await NotifyUsersInList(usersListToNotify, MessageType.MultipleChoiceQuestion, mcDto);
                    break;

                case QuestionType.TextInput:
                    var tiDto = GetTextInputQuestionDTO(question as TextInputQuestion);
                    tiDto.TimeLeft = question.SecondsPerQuestion;
                    await NotifyUsersInList(usersListToNotify, MessageType.TextInputQuestion, tiDto);
                    break;
            }
        }

        private async Task StartQuestionTimerWithUpdates(Guid roomId, int totalSeconds)
        {
            var usersListToNotify = RoomManager.GetUsersByRoomId(roomId);

            for (int secondsLeft = totalSeconds; secondsLeft >= 0; secondsLeft--)
            {
                await NotifyUsersInList(usersListToNotify, MessageType.TimeUpdate, secondsLeft);
                if (secondsLeft > 0) await Task.Delay(1000);
            }
        }

        private MultipleChoiseQuestionDTO GetMultipleChoiseQuestionDTO(MultipleChoiseQuestion question)
        {
            var questionDTO = new MultipleChoiseQuestionDTO
            {
                QuestionId = question.QuestionId,
                QuestionText = question.QuestionText,
                ImageBase64 = question.ImageBase64,
                TimeLeft = question.SecondsPerQuestion,
                AnswerOptions = question.AnswerOptions
            };

            return questionDTO;
        }

        private TextInputQuestionDTO GetTextInputQuestionDTO(TextInputQuestion question)
        {
            var questionDTO = new TextInputQuestionDTO
            {
                QuestionId = question.QuestionId,
                QuestionText = question.QuestionText,
                ImageBase64 = question.ImageBase64,
                TimeLeft = question.SecondsPerQuestion,
            };

            return questionDTO;
        }

        private async Task HandleExitRoom(ClientMessage message)
        {
            ExitRoomResponse exitRoomResponse;

            var exitRoomRequest = JsonSerializer.Deserialize<ExitRoomRequest>(message.PayloadJson);

            if (exitRoomRequest == null)
            {
                exitRoomResponse = new ExitRoomResponse
                {
                    Success = false,
                    ErrorMessage = "Некорректные данные для выхода из комнаты."
                };
            }

            else
            {
                var success = RoomManager.ExitRoom(exitRoomRequest.UserId, exitRoomRequest.RoomId, out string error);

                exitRoomResponse = new ExitRoomResponse
                {
                    Success = success,
                    ErrorMessage = (success ? string.Empty : error)
                };

                var delete = RoomManager.DeleteRoom(exitRoomRequest.RoomId);

                if (delete)
                {
                    await SendMessage<ExitRoomResponse>(MessageType.ExitRoom, exitRoomResponse);
                    await NotifyAboutRoomsListChange();
                    return;
                }

                await SendMessage<ExitRoomResponse>(MessageType.ExitRoom, exitRoomResponse);
                await NotifyAboutRoomChange(exitRoomRequest.RoomId);
                await NotifyAboutRoomsListChange();
            }
        }

        public async Task NotifyAboutRoomsListChange()
        {
            GetRoomsResponse getRoomsResponse;

            var waitingPlayersRooms = RoomManager.GetWaitingPlayersRooms();

            var roomsDTO = ConvertRoomsToDTO(waitingPlayersRooms);

            getRoomsResponse = new GetRoomsResponse
            {
                Success = true,
                RoomsList = roomsDTO
            };

            var usersListToNotify = RoomManager.GetUsersWithoutRooms();

            Logger.Log($"Отправляем уведомление свободным пользователям об изменении списка комнат (получателей: {usersListToNotify.Count})", LogType.Info);

            await NotifyUsersInList(usersListToNotify, MessageType.GetRooms, getRoomsResponse);
        }

        public async Task NotifyAboutRoomChange(Guid roomId)
        {
            GetRoomResponse getRoomResponse;

            var room = RoomManager.GetRoomByRoomId(roomId);

            var roomMembers = RoomManager.GetRoomMembersByRoomId(roomId);

            var roomMembersDTO = ConvertRoomMembersToDTO(roomMembers);

            getRoomResponse = new GetRoomResponse
            {
                Success = true,
                RoomName = room.RoomName,
                RoomMembers = roomMembersDTO,
                ErrorMessage = null
            };

            var usersListToNotify = RoomManager.GetUsersByRoomId(roomId);

            Logger.Log($"Отправляем уведомление участникам комнаты \"{room.RoomName}\" об изменении списка комнат (получателей: {usersListToNotify.Count})", LogType.Info);

            await NotifyUsersInList(usersListToNotify, MessageType.GetRoom, getRoomResponse);
        }

        public async Task NotifyUsersInList<T>(List<User> users, MessageType type, T payload)
        {
            foreach (var user in users)
            {
                var handler = GetHandlerByUserId(user.UserId);
                if (handler != null)
                {
                    await handler.SendMessage(type, payload);
                }
            }
        }

        private async Task SendMessage<T>(MessageType type, T payload)
        {
            var response = new ServerMessage
            {
                MessageType = type,
                PayloadJson = JsonSerializer.Serialize(payload)
            };

            string json = JsonSerializer.Serialize(response);
            byte[] data = Encoding.UTF8.GetBytes(json);
            await _stream.WriteAsync(data, 0, data.Length);
        }

        private async Task SendError(string errorMessage)
        {
            var errorPayload = new { Message = errorMessage };
            await SendMessage(MessageType.Error, errorPayload);
        }

        private List<MainPageRoomDTO> ConvertRoomsToDTO(List<Room> rooms)
        {
            var roomsDTO = new List<MainPageRoomDTO>();

            foreach (var room in rooms)
            {
                var roomDTO = new MainPageRoomDTO
                {
                    RoomId = room.RoomId,
                    RoomName = room.RoomName,
                    MembersCount = room.Members.Count(),
                    HasPassword = (string.IsNullOrWhiteSpace(room.RoomPassword) ? false : true)
                };

                roomsDTO.Add(roomDTO);
            }

            return roomsDTO;
        }

        private List<RoomPageMemberDTO> ConvertRoomMembersToDTO(List<RoomMember> roomMembers)
        {
            var roomMembersDTO = new List<RoomPageMemberDTO>();

            foreach (var roomMember in roomMembers)
            {
                var roomMemberDTO = new RoomPageMemberDTO
                {

                    UserName = UserManager.GetUserByUserId(roomMember.UserId).UserName,
                    IsReady = roomMember.IsReady
                };

                roomMembersDTO.Add(roomMemberDTO);
            }

            return roomMembersDTO;
        }

        private List<ResultsPageMemberDTO> ConvertRoomMembersToResultsDTO(List<RoomMember> roomMembers)
        {
            var resultsMembersDTO = new List<ResultsPageMemberDTO>();

            foreach (var roomMember in roomMembers)
            {
                var resultsMemberDTO = new ResultsPageMemberDTO
                {

                    UserName = UserManager.GetUserByUserId(roomMember.UserId).UserName,
                    Score = roomMember.Score
                };

                resultsMembersDTO.Add(resultsMemberDTO);
            }

            return resultsMembersDTO;
        }

        private static ClientHandler? GetHandlerByUserId(Guid userId)
        {
            lock (_locker)
            {
                _handlersByUserId.TryGetValue(userId, out var handler);
                return handler;
            }
        }
    }
}
