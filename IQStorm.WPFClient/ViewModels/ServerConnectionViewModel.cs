using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IQStorm.WPFClient.Services;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace IQStorm.WPFClient.ViewModels
{
    public partial class ServerConnectionViewModel : ObservableObject
    {
        private const int UdpPort = 5001;
        private const int TcpPort = 5000;
        private const string BroadcastRequest = "DISCOVER_SERVER";
        private const int UdpTimeout = 1500;

        private readonly TcpClientService _client;

        public Action? OnConnectedSuccessfully { get; set; }

        [ObservableProperty]
        private string _serverAddress;

        [ObservableProperty]
        private string _statusMessage;

        public ServerConnectionViewModel()
        {
            _client = TcpClientService.Instance;
            ServerAddress = string.Empty;
            StatusMessage = "Введите IP-адрес сервера";
        }

        [RelayCommand]
        private async Task ConnectAsync()
        {
            StatusMessage = "Подключение...";

            if (string.IsNullOrWhiteSpace(ServerAddress))
            {
                StatusMessage = "IP-адрес не указан.";
                return;
            }

            var success = await _client.ConnectAsync(ServerAddress, TcpPort);

            if (success)
            {
                StatusMessage = "Успешное подключение!";
                OnConnectedSuccessfully?.Invoke(); // навигация на LoginPage
            }
            else
            {
                StatusMessage = "Не удалось подключиться.";
            }
        }

        [RelayCommand]
        private async Task AutoDetectServerAsync()
        {
            StatusMessage = "Поиск сервера в сети...";

            try
            {
                using UdpClient udpClient = new();
                udpClient.EnableBroadcast = true;

                byte[] requestBytes = Encoding.UTF8.GetBytes(BroadcastRequest);
                IPEndPoint broadcastEndpoint = new(IPAddress.Broadcast, UdpPort);

                await udpClient.SendAsync(requestBytes, requestBytes.Length, broadcastEndpoint);

                var receiveTask = udpClient.ReceiveAsync();
                var timeoutTask = Task.Delay(UdpTimeout);

                var completedTask = await Task.WhenAny(receiveTask, timeoutTask);

                if (completedTask == timeoutTask)
                    throw new SocketException();

                var result = receiveTask.Result;
                string response = Encoding.UTF8.GetString(result.Buffer);

                if (response.StartsWith("SERVER_IP:"))
                {
                    string ip = response.Replace("SERVER_IP:", "").Trim();
                    ServerAddress = ip;
                    StatusMessage = $"Сервер найден: {ip}";
                }
                else
                {
                    StatusMessage = "Некорректный ответ от сервера.";
                }
            }
            catch (SocketException)
            {
                StatusMessage = "Сервер не найден. Убедитесь, что он запущен.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка: {ex.Message}";
            }
        }
    }
}
