using IQStorm.Shared.Enums;

namespace IQStorm.Server.Services
{
    public static class Logger
    {
        private readonly static string logFile = "log.txt";
        private readonly static object lockObj = new();

        public static void Log(string message, LogType logType)
        {
            string fullMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{logType}] {message}";
            Console.WriteLine(fullMessage);
            lock (lockObj)
            {
                File.AppendAllText(logFile, fullMessage + Environment.NewLine);
            }
        }
    }
}
