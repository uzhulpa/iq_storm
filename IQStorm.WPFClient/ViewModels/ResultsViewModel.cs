using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IQStorm.Shared.DTO;
using IQStorm.Shared.Enums;
using IQStorm.Shared.Messages;
using IQStorm.WPFClient.Services;
using System.Collections.ObjectModel;
using System.Text.Json;
using System.Windows;

namespace IQStorm.WPFClient.ViewModels
{
    public partial class ResultsViewModel : ObservableObject
    {
        private readonly TcpClientService _client;

        [ObservableProperty]
        private string _roomName;

        [ObservableProperty]
        private ObservableCollection<ResultsPageMemberDTO> _members = new();

        [ObservableProperty]
        private int _membersCount = 0;

        [ObservableProperty]
        private string _statusMessage;

        public Action? OnExitRoom { get; set; }

        public ResultsViewModel()
        {
            RoomName = string.Empty;
            StatusMessage = string.Empty;

            _client = TcpClientService.Instance;

            _client.OnMessageReceived += async (message) =>
            {
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    HandleServerMessage(message);
                });
            };

            GetResults();
        }

        private async Task GetResults()
        {
            var getResultsRequest = new GetResultsRequest
            {
                RoomId = _client.CurrentRoomId.Value
            };

            var message = new ClientMessage
            {
                MessageType = MessageType.GetResults,
                PayloadJson = JsonSerializer.Serialize(getResultsRequest)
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
                    return;
                }

                switch (serverMessage.MessageType)
                {
                    case MessageType.GetResults:
                        HandleGetResults(serverMessage);
                        break;

                    case MessageType.ExitRoom:
                        HandleExitRoom(serverMessage);
                        break;

                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Возникла непредвиденная ошибка: {ex.Message}";
            }
        }

        private void HandleExitRoom(ServerMessage message)
        {
            var exitRoomResponse = JsonSerializer.Deserialize<ExitRoomResponse>(message.PayloadJson);

            if (exitRoomResponse == null)
            {
                return;
            }

            if (exitRoomResponse.Success)
            {
                _client.CurrentRoomId = null;
                OnExitRoom?.Invoke();
            }
        }

        private void HandleGetResults(ServerMessage message)
        {
            var getResultsResponse = JsonSerializer.Deserialize<GetResultsResponse>(message.PayloadJson);

            if (getResultsResponse == null)
            {
                return;
            }

            if (getResultsResponse.Success)
            {
                RoomName = getResultsResponse.RoomName;
                MembersCount = getResultsResponse.RoomMembers.Count;

                Members.Clear();
                foreach (var memberDTO in getResultsResponse.RoomMembers)
                {
                    Members.Add(memberDTO);
                }
            }

            return;
        }

        // реле команда при нажатии на кнопку "выйти"
        [RelayCommand]
        private async Task ExitRoom()
        {
            StatusMessage = string.Empty;

            var exitRoomRequest = new ExitRoomRequest
            {
                UserId = _client.CurrentUserId.Value,
                RoomId = _client.CurrentRoomId.Value
            };

            var message = new ClientMessage
            {
                MessageType = MessageType.ExitRoom,
                PayloadJson = JsonSerializer.Serialize(exitRoomRequest)
            };

            await _client.SendAsync(message);
        }
    }
}
