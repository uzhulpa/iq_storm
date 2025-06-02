using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IQStorm.Shared.DTO;
using IQStorm.Shared.Enums;
using IQStorm.Shared.Messages;
using IQStorm.WPFClient.Services;
using System.Collections.ObjectModel;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;

namespace IQStorm.WPFClient.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly TcpClientService _client;

        public Action? OnCreateRoomRequested { get; set; }
        public Action<MainPageRoomDTO>? OnJoinRoomRequested { get; set; }

        [ObservableProperty]
        private ObservableCollection<MainPageRoomDTO> _rooms = new();

        [ObservableProperty]
        private string _statusMessage;

        public MainViewModel()
        {
            StatusMessage = "Войдите в одну из доступных комнат или создайте новую.";

            _client = TcpClientService.Instance;

            _client.OnMessageReceived += async (message) =>
            {
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    HandleServerMessage(message);
                });
            };

            GetRoomsList();
        }

        private async Task GetRoomsList()
        {
            SetStandartMessageValue();

            var getRoomRequest = new GetRoomsRequest();

            var message = new ClientMessage
            {
                MessageType = MessageType.GetRooms,
                PayloadJson = JsonSerializer.Serialize(getRoomRequest)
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
                        HandleGetRooms(serverMessage);
                        break;

                    default:
                        StatusMessage = "Неизвестный тип сообщения от сервера.";
                        break;
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка при обработке сообщения: {ex.Message}.";
            }
        }

        private void HandleGetRooms(ServerMessage serverMessage)
        {
            var getRoomsResponse = JsonSerializer.Deserialize<GetRoomsResponse>(serverMessage.PayloadJson);

            if (getRoomsResponse == null)
            {
                StatusMessage = "Ошибка разбора ответа сервера.";
                return;
            }

            if (getRoomsResponse.Success)
            {
                Rooms.Clear();
                foreach (var roomDto in getRoomsResponse.RoomsList)
                {
                    Rooms.Add(roomDto);
                }

                SetStandartMessageValue();

                return;
            }

            StatusMessage = "Не удалось получить список доступных комнат.";
        }

        private void SetStandartMessageValue()
        {
            StatusMessage = "Войдите в одну из доступных комнат или создайте новую.";
        }

        // реле команда при нажатии на кнопку "создать комнату"
        [RelayCommand]
        private void CreateRoom()
        {
            OnCreateRoomRequested?.Invoke();
        }

        // реле команда при нажатии на кнопку "войти"
        [RelayCommand]
        private void JoinRoom(MainPageRoomDTO roomDTO)
        {
            OnJoinRoomRequested?.Invoke(roomDTO);
        }
    }
}
