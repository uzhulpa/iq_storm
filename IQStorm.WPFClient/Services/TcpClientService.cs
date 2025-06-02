using IQStorm.Shared.Enums;
using IQStorm.Shared.Messages;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace IQStorm.WPFClient.Services
{
    public class TcpClientService
    {
        private static TcpClientService _instance;
        public static TcpClientService Instance => _instance ??= new TcpClientService();

        public Guid? CurrentUserId;
        public Guid? CurrentRoomId;

        public event Func<string, Task>? OnMessageReceived;

        private TcpClient _client;
        private NetworkStream _stream;

        public bool IsConnected => _client?.Connected ?? false;

        private TcpClientService()
        {
        }

        public async Task<bool> ConnectAsync(string ipAddress, int port)
        {
            try
            {
                _client = new TcpClient();
                await _client.ConnectAsync(IPAddress.Parse(ipAddress), port);
                _stream = _client.GetStream();

                // Запуск прослушивания сообщений
                _ = Task.Run(ListenAsync);

                return true;
            }
            catch
            {
                return false;
            }
        }

        // Метод для асинхронного получения сообщений
        public async Task ListenAsync()
        {
            try
            {
                while (_client?.Connected == true)
                {
                    // Чтение сообщения асинхронно
                    string message = await ReceiveAsync();

                    // Если получено сообщение, отправляем его в обработчик
                    if (!string.IsNullOrWhiteSpace(message) && OnMessageReceived != null)
                    {
                        // Асинхронно вызываем обработчик в UI потоке
                        await OnMessageReceived.Invoke(message);
                    }
                }
            }
            catch (Exception ex)
            {
                // Логирование ошибок, например, если соединение разорвано
                Console.WriteLine("Ошибка получения сообщения: " + ex.Message);
            }
        }

        public async Task SendAsync(object message)
        {
            if (_stream == null) return;

            string json = JsonSerializer.Serialize(message);
            byte[] data = Encoding.UTF8.GetBytes(json);
            await _stream.WriteAsync(data, 0, data.Length);
        }

        public async Task SendMessage(MessageType type, object payload)
        {
            var message = new ClientMessage
            {
                MessageType = type,
                PayloadJson = JsonSerializer.Serialize(payload)
            };

            await SendAsync(message);
        }

        public async Task<string> ReceiveAsync()
        {
            if (_stream == null) return string.Empty;

            byte[] buffer = new byte[4096];
            int byteCount = await _stream.ReadAsync(buffer, 0, buffer.Length);
            return Encoding.UTF8.GetString(buffer, 0, byteCount);
        }

        public async Task<ServerMessage> ReceiveMessageAsync()
        {
            // Ожидаем получения сообщения от сервера
            var buffer = new byte[4096];
            int bytesRead = await _stream.ReadAsync(buffer, 0, buffer.Length);

            if (bytesRead > 0)
            {
                var messageJson = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                return JsonSerializer.Deserialize<ServerMessage>(messageJson);
            }

            // Возвращаем null или ошибку, если не удалось получить сообщение
            return null;
        }


        public void Disconnect()
        {
            _stream?.Close();
            _client?.Close();
        }
    }
}
