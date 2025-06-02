using IQStorm.Shared.Enums;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace IQStorm.Server.Services
{
    public class UdpBroadcastService
    {
        private readonly int _listenPort;
        private readonly int _serverPort;
        private bool _isRunning;
        private Thread? _listenerThread;

        public UdpBroadcastService(int listenPort, int serverPort)
        {
            _listenPort = listenPort;
            _serverPort = serverPort;
        }

        public void Start()
        {
            _isRunning = true;
            _listenerThread = new Thread(Listen);
            _listenerThread.IsBackground = true;
            _listenerThread.Start();
        }

        private void Listen()
        {
            using var udpClient = new UdpClient(_listenPort);
            IPEndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);

            while (_isRunning)
            {
                try
                {
                    var receivedBytes = udpClient.Receive(ref remoteEP);
                    var message = Encoding.UTF8.GetString(receivedBytes);

                    if (message.Trim() == "DISCOVER_SERVER")
                    {
                        var localIP = GetLocalIPAddress();
                        var responseMessage = $"SERVER_IP:{localIP}:{_serverPort}";
                        var responseBytes = Encoding.UTF8.GetBytes(responseMessage);

                        udpClient.Send(responseBytes, responseBytes.Length, remoteEP);
                        Logger.Log($"{responseMessage}", LogType.Info);
                    }
                }
                catch (Exception ex)
                {
                    Logger.Log($"UDP: {ex.Message}", LogType.Error);
                }
            }
        }

        public void Stop()
        {
            _isRunning = false;
            _listenerThread?.Join();
        }

        private static string GetLocalIPAddress()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            var ip = host.AddressList.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
            return ip?.ToString() ?? "127.0.0.1";
        }
    }
}
