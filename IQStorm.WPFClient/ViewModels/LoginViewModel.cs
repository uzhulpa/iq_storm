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
    public partial class LoginViewModel : ObservableObject
    {
        private readonly TcpClientService _client;

        public Action? OnLoginSuccess { get; set; }

        [ObservableProperty]
        private string _username;

        [ObservableProperty]
        private string _password;

        [ObservableProperty]
        private string _statusMessage;

        public LoginViewModel()
        {
            Username = string.Empty;
            Password = string.Empty;
            StatusMessage = "Введите логин и пароль";

            _client = TcpClientService.Instance;

            _client.OnMessageReceived += async (message) =>
            {
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    HandleServerMessage(message);
                });
            };
        }

        // обработка сообщений от сервера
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
                    case MessageType.Register:
                        HandleRegisterResult(serverMessage);
                        break;

                    case MessageType.Login:
                        HandleLoginResult(serverMessage);
                        break;

                    default:
                        StatusMessage = "Неизвестный тип сообщения от сервера.";
                        break;
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка при обработке сообщения: {ex.Message}";
            }
        }
        
        // обработка результата регистрации
        private void HandleRegisterResult(ServerMessage serverMessage)
        {
            var registerResponse = JsonSerializer.Deserialize<RegisterResponse>(serverMessage.PayloadJson);
            if (registerResponse == null)
            {
                StatusMessage = "Ошибка разбора ответа сервера.";
                return;
            }

            if (serverMessage.MessageType == MessageType.Register)
            {
                StatusMessage = registerResponse.Success
                    ? "Регистрация успешна. Теперь вы можете войти."
                    : $"{registerResponse.ErrorMessage}";
            }

            else
            {
                StatusMessage = "Неожиданный тип ответа от сервера.";
            }
        }

        // обработка результата входа
        private void HandleLoginResult(ServerMessage serverMessage)
        {
            var loginResult = JsonSerializer.Deserialize<LoginResponse>(serverMessage.PayloadJson);
            if (loginResult == null)
            {
                StatusMessage = "Некорректный формат данных от сервера.";
                return;
            }

            if (loginResult.Success)
            {
                StatusMessage = "Успешный вход!";
                _client.CurrentUserId = loginResult.UserId;
                OnLoginSuccess?.Invoke(); // навигация на MainPage
            }
            else
            {
                StatusMessage = $"{loginResult.ErrorMessage}";
            }
        }

        // реле команда при нажатии на кнопку "регистрация"
        [RelayCommand]
        private async Task RegisterAsync()
        {
            StatusMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
                StatusMessage = "Все поля обязательны.";
                return;
            }

            if (!_client.IsConnected)
            {
                StatusMessage = "Нет подключения к серверу.";
                return;
            }

            var registerRequest = new RegisterRequest
            {
                UserName = Username,
                Password = Password
            };

            var message = new ClientMessage
            {
                MessageType = MessageType.Register,
                PayloadJson = JsonSerializer.Serialize(registerRequest)
            };

            await _client.SendAsync(message);
        }

        // реле команда при нажатии на кнопку "вход"
        [RelayCommand]
        private async Task LoginAsync()
        {
            StatusMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
                StatusMessage = "Все поля обязательны.";
                return;
            }

            if (!_client.IsConnected)
            {
                StatusMessage = "Нет подключения к серверу.";
                return;
            }

            var loginRequest = new LoginRequest
            {
                UserName = Username,
                Password = Password
            };

            var message = new ClientMessage
            {
                MessageType = MessageType.Login,
                PayloadJson = JsonSerializer.Serialize(loginRequest)
            };

            await _client.SendAsync(message);
        }
    }
}
