using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IQStorm.Shared.DTO;
using IQStorm.Shared.Enums;
using IQStorm.Shared.Messages;
using IQStorm.WPFClient.Services;
using System.Text.Json;
using System.Windows;

namespace IQStorm.WPFClient.ViewModels
{
    public partial class CreateRoomViewModel : ObservableObject
    {
        private readonly TcpClientService _client;

        [ObservableProperty]
        private string _roomName;

        [ObservableProperty]
        private int? _numberOfQuestions = 5;

        [ObservableProperty]
        private int _maxNumberOfQuestions;

        [ObservableProperty]
        private bool _isPrivate;

        [ObservableProperty]
        private string _roomPassword;

        [ObservableProperty]
        private string _statusMessage;

        public Action? OnRoomCreatedSuccessfully { get; set; }
        public Action? OnCancel { get; set; }

        public CreateRoomViewModel()
        {
            RoomName = string.Empty;
            RoomPassword = string.Empty;
            StatusMessage = "Введите название комнаты, количество вопросов и пароль (опционально) для создания комнаты.";

            _client = TcpClientService.Instance;

            _client.OnMessageReceived += async (message) =>
            {
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    HandleServerMessage(message);
                });
            };

            _ = GetMaxNumberOfQuestions();
        }

        private async Task GetMaxNumberOfQuestions()
        {
            var getNumberOfQuestionsRequest = new GetNumberOfQuestionsRequest { };

            var message = new ClientMessage
            {
                MessageType = MessageType.GetMaxNumberOfQuestions,
                PayloadJson = JsonSerializer.Serialize(getNumberOfQuestionsRequest)
            };

            await _client.SendAsync(message);
        }

        private void HandleServerMessage(string message)
        {
            try
            {
                var serverMessage = JsonSerializer.Deserialize<ServerMessage>(message);
                if (serverMessage == null)
                {
                    StatusMessage = "Ошибка разбора ответа сервера.";
                    return;
                }

                switch (serverMessage.MessageType)
                {
                    case MessageType.GetRooms:
                        break;

                    case MessageType.CreateRoom:
                        HandleCreateRoom(serverMessage);
                        break;

                    case MessageType.GetMaxNumberOfQuestions:
                        HandleGetMaxNumberOfQuestions(serverMessage);
                        break;

                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка при обработке сообщения: {ex.Message}";
            }
        }

        private void HandleCreateRoom(ServerMessage serverMessage)
        {
            var createRoomResponse = JsonSerializer.Deserialize<CreateRoomResponse>(serverMessage.PayloadJson);

            if (createRoomResponse == null)
            {
                StatusMessage = "Некорректный формат данных от сервера.";
                return;
            }

            if (!createRoomResponse.Success)
            {
                StatusMessage = (string.IsNullOrEmpty(createRoomResponse.ErrorMessage) ? string.Empty : createRoomResponse.ErrorMessage);
                return;
            }

            _client.CurrentRoomId = createRoomResponse.RoomId;

            StatusMessage = "Успешное создание комнаты!";

            OnRoomCreatedSuccessfully?.Invoke();
        }

        private void HandleGetMaxNumberOfQuestions(ServerMessage serverMessage)
        {
            var getMaxNumberOfQuestionsResponse = JsonSerializer.Deserialize<GetNumberOfQuestionsResponse>(serverMessage.PayloadJson);

            if (getMaxNumberOfQuestionsResponse == null)
            {
                StatusMessage = "Некорректный формат данных от сервера.";
                return;
            }

            MaxNumberOfQuestions = getMaxNumberOfQuestionsResponse.NumberOfQuestions;
        }

        // реле команда при нажатии на кнопку "отмена"
        [RelayCommand]
        private void CancelRoomCreation()
        {
            StatusMessage = "Выход из страницы регистрации.";
            OnCancel?.Invoke();
        }

        // реле команда при нажатии на кнопку "создать комнату"
        [RelayCommand]
        private async Task CreateRoom()
        {
            StatusMessage = string.Empty;

            if (!NumberOfQuestions.HasValue)
            {
                StatusMessage = "Укажите количество вопросов.";
                return;
            }

            if (NumberOfQuestions.Value < 1 || NumberOfQuestions.Value > MaxNumberOfQuestions)
            {
                StatusMessage = $"Количество вопросов должно находиться в диапазоне от 1 до {MaxNumberOfQuestions}.";
                return;
            }

            if (string.IsNullOrWhiteSpace(RoomName))
            {
                StatusMessage = "Название комнаты обязательно.";
                return;
            }

            StatusMessage = "Запрос на создание комнаты отправлен.";

            var createRoomRequest = new CreateRoomRequest
            {
                CreatorId = _client.CurrentUserId.Value,
                RoomName = this.RoomName,
                NumberOfQuestions = this.NumberOfQuestions.Value,
                Password = (IsPrivate ? RoomPassword : string.Empty)
            };

            var message = new ClientMessage
            {
                MessageType = MessageType.CreateRoom,
                PayloadJson = JsonSerializer.Serialize(createRoomRequest)
            };

            await _client.SendAsync(message);
        }
    }
}
