using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IQStorm.Shared.DTO;
using IQStorm.Shared.Enums;
using IQStorm.Shared.Messages;
using IQStorm.WPFClient.Services;
using IQStorm.WPFClient.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;

namespace IQStorm.WPFClient.ViewModels
{
    public partial class JoinRoomViewModel : ObservableObject
    {
        private readonly TcpClientService _client;

        [ObservableProperty]
        private Guid _roomId;

        [ObservableProperty]
        private string _roomName;

        [ObservableProperty]
        private bool _isPrivate;

        [ObservableProperty]
        private string _roomPassword;

        [ObservableProperty]
        private string _statusMessage;

        public Action? OnRoomJoinedSuccessfully { get; set; }
        public Action? OnCancel { get; set; }

        public JoinRoomViewModel(MainPageRoomDTO roomDTO)
        {
            RoomId = roomDTO.RoomId;
            RoomName = roomDTO.RoomName;
            IsPrivate = roomDTO.HasPassword;
            RoomPassword = string.Empty;
            StatusMessage = "Вы пытаетесь присоединиться к этой комнате.";

            _client = TcpClientService.Instance;

            _client.OnMessageReceived += async (message) =>
            {
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    HandleServerMessage(message);
                });
            };
        }

        // если успешно joinroomresponse, то добавить currentroomid

        private async Task HandleServerMessage(string message)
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

                    case MessageType.JoinRoom:
                        HandleJoinRoom(serverMessage);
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

        private void HandleJoinRoom(ServerMessage serverMessage)
        {
            var joinRoomResponse = JsonSerializer.Deserialize<JoinRoomResponse>(serverMessage.PayloadJson);
            if (joinRoomResponse == null)
            {
                StatusMessage = "Некорректный формат данных от сервера.";
                return;
            }

            if (joinRoomResponse.Success)
            {
                StatusMessage = "Успешное присоединение!";
                _client.CurrentRoomId = RoomId;
                OnRoomJoinedSuccessfully?.Invoke(); // навигация на RoomPage
            }

            else
            {
                StatusMessage = $"{joinRoomResponse.ErrorMessage}";
            }
            
        }

        // реле команда при нажатии на кнопку "отмена"
        [RelayCommand]
        private void Cancel()
        {
            StatusMessage = "Выход из страницы присоединения.";
            OnCancel?.Invoke();
        }

        // реле команда при нажатии на кнопку "присоединиться"
        [RelayCommand]
        private async Task JoinRoom()
        {
            StatusMessage = string.Empty;

            if (IsPrivate && string.IsNullOrEmpty(RoomPassword))
            {
                StatusMessage = "Поле пароля обязательно.";
                return;
            }

            if (!_client.IsConnected)
            {
                StatusMessage = "Нет подключения к серверу.";
                return;
            }

            var joinRoomRequest = new JoinRoomRequest
            {
                UserId = _client.CurrentUserId.Value,
                RoomId = this.RoomId,
                RoomPassword = (IsPrivate ? this.RoomPassword : null)
            };

            var message = new ClientMessage
            {
                MessageType = MessageType.JoinRoom,
                PayloadJson = JsonSerializer.Serialize(joinRoomRequest)
            };

            await _client.SendAsync(message);
        }
    }
}
