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

                case MessageType.GetMaxNumberOfQuestions:
                    await HandleGetMaxNumberOfQuestions(message);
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
            Logger.Log($"Starting user registration process", LogType.Info);
            RegisterResponse registerResponse;

            var registerRequest = JsonSerializer.Deserialize<RegisterRequest>(message.PayloadJson);

            if (registerRequest == null)
            {
                Logger.Log("Registration failed: Invalid request data", LogType.Error);
                registerResponse = new RegisterResponse
                {
                    Success = false,
                    ErrorMessage = "Некорректные данные для регистрации"
                };
            }
            else
            {
                Logger.Log($"Attempting to register user: {registerRequest.UserName}", LogType.Info);
                var success = UserManager.Register(registerRequest.UserName, registerRequest.Password, out string errorMessage);

                registerResponse = new RegisterResponse
                {
                    Success = success,
                    ErrorMessage = (success ? null : errorMessage)
                };

                Logger.Log($"Registration result for {registerRequest.UserName}: {(success ? "Success" : $"Failed - {errorMessage}")}", LogType.Info);
            }

            await SendMessage<RegisterResponse>(MessageType.Register, registerResponse);
        }

        // обработка попытки входа в аккаунт
        private async Task HandleLogin(ClientMessage message)
        {
            Logger.Log("Starting login process", LogType.Info);
            LoginResponse loginResponse;

            var loginRequest = JsonSerializer.Deserialize<LoginRequest>(message.PayloadJson);

            if (loginRequest == null)
            {
                Logger.Log("Login failed: Invalid request data", LogType.Error);
                loginResponse = new LoginResponse
                {
                    UserId = null,
                    Success = false,
                    ErrorMessage = "Некорректные данные для входа"
                };
            }
            else
            {
                Logger.Log($"Attempting login for user: {loginRequest.UserName}", LogType.Info);
                Guid? userId = UserManager.Login(loginRequest.UserName, loginRequest.Password, out string errorMessage);

                loginResponse = new LoginResponse
                {
                    UserId = userId,
                    Success = (userId.HasValue ? true : false),
                    ErrorMessage = errorMessage
                };

                if (userId.HasValue)
                {
                    Logger.Log($"Login successful for user {loginRequest.UserName} (ID: {userId})", LogType.Info);
                    _handlersByUserId[userId.Value] = this;
                    _currentUserId = userId.Value;
                }
                else
                {
                    Logger.Log($"Login failed for user {loginRequest.UserName}: {errorMessage}", LogType.Warning);
                }
            }

            await SendMessage<LoginResponse>(MessageType.Login, loginResponse);
        }

        private async Task HandleGetRooms(ClientMessage message)
        {
            Logger.Log("Processing get rooms request", LogType.Info);
            GetRoomsResponse getRoomsResponse;

            var waitingPlayersRooms = RoomManager.GetWaitingPlayersRooms();
            Logger.Log($"Found {waitingPlayersRooms.Count} waiting rooms", LogType.Info);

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
                NumberOfQuestions = room.NumberOfQuestions,
                RoomMembers = roomMembersDTO,
                ErrorMessage = null
            };

            await SendMessage<GetRoomResponse>(MessageType.GetRoom, getRoomResponse);
        }

        private async Task HandleGetMaxNumberOfQuestions(ClientMessage message)
        {
            var getMaxNumberOfQuestionsRequest = JsonSerializer.Deserialize<GetNumberOfQuestionsRequest>(message.PayloadJson);

            int numberOfQuestions = QuizManager.GetNumberOfQuestions();

            var getMaxNumberOfQuestionsResponse = new GetNumberOfQuestionsResponse
            {
                NumberOfQuestions = numberOfQuestions
            };

            await SendMessage<GetNumberOfQuestionsResponse>(MessageType.GetMaxNumberOfQuestions, getMaxNumberOfQuestionsResponse);
        }

        private async Task HandleCreateRoom(ClientMessage message)
        {
            Logger.Log("Starting room creation process", LogType.Info);
            CreateRoomResponse createRoomResponse;

            var createRoomRequest = JsonSerializer.Deserialize<CreateRoomRequest>(message.PayloadJson);

            if (createRoomRequest == null)
            {
                Logger.Log("Room creation failed: Invalid request data", LogType.Error);
                createRoomResponse = new CreateRoomResponse
                {
                    Success = false,
                    ErrorMessage = "Некорректные данные для создания комнаты."
                };
            }
            else
            {
                Logger.Log($"Attempting to create room '{createRoomRequest.RoomName}' by user {createRoomRequest.CreatorId}", LogType.Info);
                var room = RoomManager.CreateRoom(createRoomRequest.CreatorId, createRoomRequest.RoomName, createRoomRequest.NumberOfQuestions, createRoomRequest.Password, out string error);

                if (room == null)
                {
                    Logger.Log($"Room creation failed: {error}", LogType.Error);
                    createRoomResponse = new CreateRoomResponse
                    {
                        Success = false,
                        ErrorMessage = error
                    };
                }
                else
                {
                    Logger.Log($"Room '{room.RoomName}' (ID: {room.RoomId}, Questions = {room.NumberOfQuestions}) created successfully", LogType.Info);
                    createRoomResponse = new CreateRoomResponse
                    {
                        RoomId = room.RoomId,
                        Success = true,
                        ErrorMessage = string.Empty
                    };
                }
            }

            await SendMessage<CreateRoomResponse>(MessageType.CreateRoom, createRoomResponse);
            await NotifyAboutRoomsListChange();
        }

        private async Task HandleJoinRoom(ClientMessage message)
        {
            Logger.Log("Starting room join process", LogType.Info);
            JoinRoomResponse joinRoomResponse;

            var joinRoomRequest = JsonSerializer.Deserialize<JoinRoomRequest>(message.PayloadJson);

            if (joinRoomRequest == null)
            {
                Logger.Log("Room join failed: Invalid request data", LogType.Error);
                joinRoomResponse = new JoinRoomResponse
                {
                    Success = false,
                    ErrorMessage = "Некорректные данные для присоединения к комнате."
                };
            }
            else
            {
                Logger.Log($"User {joinRoomRequest.UserId} attempting to join room {joinRoomRequest.RoomId}", LogType.Info);
                var success = RoomManager.JoinRoom(joinRoomRequest.UserId, joinRoomRequest.RoomId, joinRoomRequest.RoomPassword, out string error);

                joinRoomResponse = new JoinRoomResponse
                {
                    Success = success,
                    ErrorMessage = (success ? string.Empty : error)
                };

                Logger.Log($"Join room result for user {joinRoomRequest.UserId}: {(success ? "Success" : $"Failed - {error}")}", LogType.Info);
            }

            await SendMessage<JoinRoomResponse>(MessageType.JoinRoom, joinRoomResponse);
            await NotifyAboutRoomChange(joinRoomRequest.RoomId);
            await NotifyAboutRoomsListChange();
        }

        private async Task HandleSetReady(ClientMessage message)
        {
            Logger.Log("Processing set ready status", LogType.Info);
            SetReadyResponse setReadyResponse;

            var setReadyRequest = JsonSerializer.Deserialize<SetReadyRequest>(message.PayloadJson);

            if (setReadyRequest == null)
            {
                Logger.Log("Set ready failed: Invalid request data", LogType.Error);
                setReadyResponse = new SetReadyResponse
                {
                    Success = false,
                    ErrorMessage = "Некорректные данные для подтверждения готовности."
                };
            }
            else
            {
                Logger.Log($"Setting ready status for user {setReadyRequest.UserId} in room {setReadyRequest.RoomId}", LogType.Info);
                var success = RoomManager.SetReady(setReadyRequest.UserId, setReadyRequest.RoomId, out string error);

                setReadyResponse = new SetReadyResponse
                {
                    Success = success,
                    ErrorMessage = (success ? string.Empty : error)
                };

                Logger.Log($"Set ready result: {(success ? "Success" : $"Failed - {error}")}", LogType.Info);
            }

            await SendMessage<SetReadyResponse>(MessageType.SetReady, setReadyResponse);
            await NotifyAboutRoomChange(setReadyRequest.RoomId);

            var room = RoomManager.GetRoomByRoomId(setReadyRequest.RoomId);
            if (room?.RoomStatus == RoomStatus.InGame)
            {
                Logger.Log($"Room {setReadyRequest.RoomId} is starting the game", LogType.Info);
                await NotifyAboutRoomsListChange();
                SendFirstQuestion(setReadyRequest.RoomId);
            }
        }

        private async Task HandleChoiseAnswer(ClientMessage message)
        {
            Logger.Log("Processing choice answer", LogType.Info);
            SendChoiseAnswerResponse sendChoiseAnswerResponse;

            var sendChoiseRequest = JsonSerializer.Deserialize<SendChoiseAnswerRequest>(message.PayloadJson);

            if (sendChoiseRequest == null)
            {
                Logger.Log("Choice answer processing failed: Invalid request data", LogType.Error);
                sendChoiseAnswerResponse = new SendChoiseAnswerResponse
                {
                    Success = false,
                    ErrorMessage = "Некорректные данные для ответа."
                };
            }
            else
            {
                Logger.Log($"Processing choice answer from user {sendChoiseRequest.UserId} for room {sendChoiseRequest.RoomId}", LogType.Info);
                var room = RoomManager.GetRoomByRoomId(sendChoiseRequest.RoomId);

                if (room?.RoomStatus != RoomStatus.InGame)
                {
                    Logger.Log($"Choice answer rejected: Room {sendChoiseRequest.RoomId} is not in game state", LogType.Warning);
                    sendChoiseAnswerResponse = new SendChoiseAnswerResponse
                    {
                        Success = false,
                        ErrorMessage = "Игра не активна"
                    };
                }
                else
                {
                    bool isCorrect;
                    string correctAnswer;
                    string error;
                    bool success = QuizManager.ProcessChoiseAnswer(
                        room.CurrentQuizGameId,
                        sendChoiseRequest.UserId,
                        sendChoiseRequest.AnswerIndex,
                        out isCorrect,
                        out correctAnswer,
                        out error);

                    Logger.Log($"Answer processing result: Success={success}, IsCorrect={isCorrect}, Error={error}", LogType.Info);

                    if (success && isCorrect)
                    {
                        var member = room.Members.FirstOrDefault(m => m.UserId == sendChoiseRequest.UserId);
                        if (member != null)
                        {
                            member.Score = QuizManager.CalculateUserScore(room.CurrentQuizGameId, sendChoiseRequest.UserId);
                            Logger.Log($"Updated score for user {sendChoiseRequest.UserId}: {member.Score}", LogType.Info);
                        }
                    }

                    sendChoiseAnswerResponse = new SendChoiseAnswerResponse
                    {
                        Success = true,
                        IsCorrect = isCorrect,
                        CorrectAnswer = correctAnswer,
                        ErrorMessage = string.Empty
                    };
                }
            }

            await SendMessage<SendChoiseAnswerResponse>(MessageType.ChoiseAnswer, sendChoiseAnswerResponse);
        }

        private async Task HandleTextAnswer(ClientMessage message)
        {
            Logger.Log("Processing text answer", LogType.Info);
            SendTextAnswerResponse sendTextAnswerResponse;

            var sendTextRequest = JsonSerializer.Deserialize<SendTextAnswerRequest>(message.PayloadJson);

            if (sendTextRequest == null)
            {
                Logger.Log("Text answer processing failed: Invalid request data", LogType.Error);
                sendTextAnswerResponse = new SendTextAnswerResponse
                {
                    Success = false,
                    ErrorMessage = "Некорректные данные для ответа."
                };
            }
            else
            {
                Logger.Log($"Processing text answer from user {sendTextRequest.UserId} for room {sendTextRequest.RoomId}", LogType.Info);
                var room = RoomManager.GetRoomByRoomId(sendTextRequest.RoomId);

                if (room?.RoomStatus != RoomStatus.InGame)
                {
                    Logger.Log($"Text answer rejected: Room {sendTextRequest.RoomId} is not in game state", LogType.Warning);
                    sendTextAnswerResponse = new SendTextAnswerResponse
                    {
                        Success = false,
                        ErrorMessage = "Игра не активна"
                    };
                }
                else
                {
                    bool isCorrect;
                    string correctAnswer;
                    string error;
                    bool success = QuizManager.ProcessTextAnswer(
                        room.CurrentQuizGameId,
                        sendTextRequest.UserId,
                        sendTextRequest.UserAnswer,
                        out isCorrect,
                        out correctAnswer,
                        out error);

                    Logger.Log($"Answer processing result: Success={success}, IsCorrect={isCorrect}, Error={error}", LogType.Info);

                    if (success && isCorrect)
                    {
                        var member = room.Members.FirstOrDefault(m => m.UserId == sendTextRequest.UserId);
                        if (member != null)
                        {
                            member.Score = QuizManager.CalculateUserScore(room.CurrentQuizGameId, sendTextRequest.UserId);
                            Logger.Log($"Updated score for user {sendTextRequest.UserId}: {member.Score}", LogType.Info);
                        }
                    }

                    sendTextAnswerResponse = new SendTextAnswerResponse
                    {
                        Success = true,
                        IsCorrect = isCorrect,
                        CorrectAnswer = correctAnswer,
                        ErrorMessage = string.Empty
                    };
                }
            }

            await SendMessage<SendTextAnswerResponse>(MessageType.TextAnswer, sendTextAnswerResponse);
        }

        private async Task HandleGetResults(ClientMessage message)
        {
            Logger.Log("Processing get results request", LogType.Info);
            GetResultsResponse getResultsResponse;

            var getResultsRequest = JsonSerializer.Deserialize<GetResultsRequest>(message.PayloadJson);

            if (getResultsRequest == null)
            {
                Logger.Log("Get results failed: Invalid request data", LogType.Error);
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
                Logger.Log($"Get results failed: Room {getResultsRequest.RoomId} not found", LogType.Error);
                getResultsResponse = new GetResultsResponse
                {
                    Success = false,
                    RoomName = string.Empty,
                    RoomMembers = new List<ResultsPageMemberDTO>(),
                    ErrorMessage = "Не удалось найти комнату"
                };
            }
            else
            {
                Logger.Log($"Retrieving results for room {getResultsRequest.RoomId}", LogType.Info);
                var roomMembers = RoomManager.GetRoomMembersByRoomId(getResultsRequest.RoomId);
                var roomMembersDTO = ConvertRoomMembersToResultsDTO(roomMembers);

                getResultsResponse = new GetResultsResponse
                {
                    Success = true,
                    RoomName = room.RoomName,
                    RoomMembers = roomMembersDTO,
                    ErrorMessage = null
                };

                Logger.Log($"Retrieved results for {roomMembersDTO.Count} members in room {room.RoomName}", LogType.Info);
            }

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
            if (room == null)
            {
                Logger.Log($"Failed to process quiz questions: Room {roomId} not found", LogType.Error);
                return;
            }

            var usersListToNotify = RoomManager.GetUsersByRoomId(roomId);
            var quizGame = QuizManager.GetQuizGameByQuizGameId(room.CurrentQuizGameId);

            if (quizGame == null)
            {
                Logger.Log($"Failed to process quiz questions: Quiz game not found for room {roomId}", LogType.Error);
                return;
            }

            try
            {
                int questionCount = 0;
                while (true)
                {
                    var question = QuizManager.PeekNextQuestion(room.CurrentQuizGameId, out string err);
                    if (question == null)
                    {
                        Logger.Log($"No more questions available. Total questions processed: {questionCount}", LogType.Info);
                        break;
                    }
                    QuizManager.MoveToNextQuestion(room.CurrentQuizGameId);
                    Logger.Log($"Processing question {questionCount + 1}", LogType.Info);
                    await SendQuestion(roomId, question);

                    // Wait for the question duration
                    await Task.Delay(TimeSpan.FromSeconds(question.SecondsPerQuestion));

                    // Move to next question only after the time has elapsed
                    //if (!QuizManager.MoveToNextQuestion(room.CurrentQuizGameId))
                    //{
                    //    Logger.Log($"Failed to move to next question after question {questionCount + 1}", LogType.Error);
                    //    break;
                    //}

                    questionCount++;
                }

                Logger.Log($"Quiz finished for room {roomId}. Total questions: {questionCount}", LogType.Info);
                await NotifyUsersInList(usersListToNotify, MessageType.QuizFinished, new QuizFinishDTO { Success = true });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error during quiz processing: {ex.Message}", LogType.Error);
                await NotifyUsersInList(usersListToNotify, MessageType.QuizFinished, new QuizFinishDTO { Success = false });
            }
        }

        private async Task SendQuestion(Guid roomId, Question question)
        {
            try
            {
                var usersListToNotify = RoomManager.GetUsersByRoomId(roomId);
                if (usersListToNotify == null || !usersListToNotify.Any())
                {
                    Logger.Log($"No users to notify in room {roomId}", LogType.Warning);
                    return;
                }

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

                    default:
                        Logger.Log($"Unsupported question type: {question.Type}", LogType.Error);
                        break;
                }

                // Start the timer updates in the background
                _ = StartQuestionTimerWithUpdates(roomId, question.SecondsPerQuestion);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error sending question: {ex.Message}", LogType.Error);
            }
        }

        private async Task StartQuestionTimerWithUpdates(Guid roomId, int totalSeconds)
        {
            try
            {
                var usersListToNotify = RoomManager.GetUsersByRoomId(roomId);
                if (usersListToNotify == null || !usersListToNotify.Any()) return;

                for (int secondsLeft = totalSeconds - 1; secondsLeft >= 0; secondsLeft--)
                {
                    await NotifyUsersInList(usersListToNotify, MessageType.TimeUpdate, secondsLeft);
                    await Task.Delay(1000);
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"Error in timer updates: {ex.Message}", LogType.Error);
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
            Logger.Log("Processing room exit request", LogType.Info);
            ExitRoomResponse exitRoomResponse;

            var exitRoomRequest = JsonSerializer.Deserialize<ExitRoomRequest>(message.PayloadJson);

            if (exitRoomRequest == null)
            {
                Logger.Log("Room exit failed: Invalid request data", LogType.Error);
                exitRoomResponse = new ExitRoomResponse
                {
                    Success = false,
                    ErrorMessage = "Некорректные данные для выхода из комнаты."
                };
            }
            else
            {
                Logger.Log($"User {exitRoomRequest.UserId} attempting to exit room {exitRoomRequest.RoomId}", LogType.Info);
                var success = RoomManager.ExitRoom(exitRoomRequest.UserId, exitRoomRequest.RoomId, out string error);

                exitRoomResponse = new ExitRoomResponse
                {
                    Success = success,
                    ErrorMessage = (success ? string.Empty : error)
                };

                Logger.Log($"Exit room result: {(success ? "Success" : $"Failed - {error}")}", LogType.Info);

                var delete = RoomManager.DeleteRoom(exitRoomRequest.RoomId);
                Logger.Log($"Room deletion attempt: {(delete ? "Success" : "Not deleted/Not empty")}", LogType.Info);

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
                NumberOfQuestions = room.NumberOfQuestions,
                RoomMembers = roomMembersDTO,
                ErrorMessage = null
            };

            var usersListToNotify = RoomManager.GetUsersByRoomId(roomId);

            Logger.Log($"Отправляем уведомление участникам комнаты \"{room.RoomName}\" об изменении списка комнат (получателей: {usersListToNotify.Count})", LogType.Info);

            await NotifyUsersInList(usersListToNotify, MessageType.GetRoom, getRoomResponse);
        }

        public async Task NotifyUsersInList<T>(List<User> users, MessageType type, T payload)
        {
            Logger.Log($"Отправляем уведомление пользователям ({users.Count}): {type}", LogType.Info);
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
