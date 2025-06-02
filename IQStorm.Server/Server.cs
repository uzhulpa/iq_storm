using IQStorm.Server.Services;
using IQStorm.Shared.Enums;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace IQStorm.Server
{
    public class Server
    {
        private const int TcpPort = 5000;
        private const int UdpPort = 5001;

        public Server() { }

        public async Task Start()
        {
            Logger.Log("Сервер запускается...", LogType.Info);

            var udpTask = StartUdpListener();
            var tcpTask = StartTcpListener();

            await Task.WhenAll(udpTask, tcpTask);
        }

        private async Task StartUdpListener()
        {
            using UdpClient udpServer = new UdpClient(UdpPort);
            Logger.Log($"UDP-слушатель запущен на порту {UdpPort}.", LogType.Info);

            while (true)
            {
                var result = await udpServer.ReceiveAsync();
                string msg = Encoding.UTF8.GetString(result.Buffer);

                if (msg == "DISCOVER_SERVER")
                {
                    Logger.Log($"Получен DISCOVER_SERVER от {result.RemoteEndPoint}", LogType.Info);

                    string response = $"SERVER_IP:{GetLocalIPAddress()}";
                    byte[] data = Encoding.UTF8.GetBytes(response);
                    await udpServer.SendAsync(data, data.Length, result.RemoteEndPoint);
                }
            }
        }

        private async Task StartTcpListener()
        {
            TcpListener listener = new TcpListener(IPAddress.Any, TcpPort);
            listener.Start();
            Logger.Log($"TCP-сервер запущен на порту {TcpPort}", LogType.Info);

            while (true)
            {
                TcpClient client = await listener.AcceptTcpClientAsync();
                Logger.Log($"Подключён клиент: {client.Client.RemoteEndPoint}", LogType.Info);
                _ = Task.Run(() => new ClientHandler(client).HandleAsync());
            }
        }

        private string GetLocalIPAddress()
        {
            foreach (var ip in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                    return ip.ToString();
            }
            return "127.0.0.1";
        }
    }
}
