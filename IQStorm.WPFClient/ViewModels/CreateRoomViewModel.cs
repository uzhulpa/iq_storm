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
            StatusMessage = "Введите название комнаты и пароль (опционально) для создания комнаты.";

            _client = TcpClientService.Instance;

            _client.OnMessageReceived += async (message) =>
            {
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    HandleServerMessage(message);
                });
            };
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

                    default:
                        StatusMessage = $"Неизвестный тип сообщения от сервера: {serverMessage.MessageType}";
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
