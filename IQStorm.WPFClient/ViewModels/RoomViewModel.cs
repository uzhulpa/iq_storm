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
    public partial class RoomViewModel : ObservableObject
    {
        private readonly TcpClientService _client;

        [ObservableProperty]
        private string _roomName;

        [ObservableProperty]
        private int _numberOfQuestions;

        [ObservableProperty]
        private ObservableCollection<RoomPageMemberDTO> _members = new();

        [ObservableProperty]
        private int _membersCount = 0;

        [ObservableProperty]
        private string _statusMessage;

        public Action? OnExitRoom { get; set; }
        public Action<MultipleChoiseQuestionDTO>? OnMultipleChoiseQuestionReceived { get; set; }
        public Action<TextInputQuestionDTO>? OnTextInputQuestionReceived { get; set; }

        public RoomViewModel()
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

            _ = GetRoom();
        }

        private async Task GetRoom()
        {

            var getRoomRequest = new GetRoomRequest
            {
                RoomId = _client.CurrentRoomId.Value
            };

            var message = new ClientMessage
            {
                MessageType = MessageType.GetRoom,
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
                    return;
                }

                switch (serverMessage.MessageType)
                {
                    case MessageType.GetRoom:
                        HandleGetRoom(serverMessage);
                        break;

                    case MessageType.SetReady:
                        HandleSetReady(serverMessage);
                        break;

                    case MessageType.ExitRoom:
                        HandleExitRoom(serverMessage);
                        break;

                    case MessageType.MultipleChoiceQuestion:
                        HandleMultipleChoiseQuestion(serverMessage);
                        break;

                    case MessageType.TextInputQuestion:
                        HandleTextInputQuestion(serverMessage);
                        break;

                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
            }
        }

        private void HandleGetRoom(ServerMessage message)
        {
            var getRoomResponse = JsonSerializer.Deserialize<GetRoomResponse>(message.PayloadJson);

            if (getRoomResponse == null)
            {
                return;
            }

            if (getRoomResponse.Success)
            {
                RoomName = getRoomResponse.RoomName;
                NumberOfQuestions = getRoomResponse.NumberOfQuestions;
                MembersCount = getRoomResponse.RoomMembers.Count;

                Members.Clear();
                foreach (var roomMemberDTO in getRoomResponse.RoomMembers)
                {
                    Members.Add(roomMemberDTO);
                }

                return;
            }
        }

        private void HandleSetReady(ServerMessage message)
        {
            var setReadyResponse = JsonSerializer.Deserialize<SetReadyResponse>(message.PayloadJson);

            if (setReadyResponse == null)
            {
                return;
            }

            if (!setReadyResponse.Success)
            {
                StatusMessage = setReadyResponse.ErrorMessage;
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

        private void HandleMultipleChoiseQuestion(ServerMessage message)
        {
            var questionDTO = JsonSerializer.Deserialize<MultipleChoiseQuestionDTO>(message.PayloadJson);

            if (questionDTO == null)
            {
                return;
            }

            OnMultipleChoiseQuestionReceived?.Invoke(questionDTO);
        }

        private void HandleTextInputQuestion(ServerMessage message)
        {
            var questionDTO = JsonSerializer.Deserialize<TextInputQuestionDTO>(message.PayloadJson);

            if (questionDTO == null)
            {
                return;
            }

            OnTextInputQuestionReceived?.Invoke(questionDTO);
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

        // реле команда при нажатии на кнопку "готов"
        [RelayCommand]
        private async Task SetReady()
        {
            // userId, roomId
            StatusMessage = string.Empty;

            var setReadyRequest = new SetReadyRequest
            {
                UserId = _client.CurrentUserId.Value,
                RoomId = _client.CurrentRoomId.Value
            };

            var message = new ClientMessage
            {
                MessageType = MessageType.SetReady,
                PayloadJson = JsonSerializer.Serialize(setReadyRequest)
            };

            await _client.SendAsync(message);
        }
    }
}
