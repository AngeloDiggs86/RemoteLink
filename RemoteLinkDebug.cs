using RemoteLink.Events;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.CompilerServices;
namespace RemoteLink.Debug
{
    public static class Logger
    {
        public static event Action<string, LogLevel> OnLogMessage;

        public enum LogLevel
        {
            INFO,
            WARNING,
            ERROR,
            DEBUG
        }

        // Generic Log Method
        public static void Log<T>(
            T message, 
            LogLevel level = LogLevel.INFO,
            [CallerFilePath] string file = "",
            [CallerLineNumber] int line = 0)
        {
            string formattedMessage = FormatMessage(message, level, file, line);
            OnLogMessage?.Invoke(formattedMessage, level);
        }

        // Specific Log Methods (Optional, for convenience)
        public static void LogInfo<T>(T message) => Log(message, LogLevel.INFO);
        public static void LogWarning<T>(T message) => Log(message, LogLevel.WARNING);
        public static void LogError<T>(T message) => Log(message, LogLevel.ERROR);
        public static void LogDebug<T>(T message) => Log(message, LogLevel.DEBUG);

        // Log byte array as hex
        public static void LogHex(byte[] data, string label = "Hex Data", LogLevel level = LogLevel.DEBUG)
        {
            if (data == null || data.Length == 0)
            {
                return;
            }

            string hexString = BitConverter.ToString(data).Replace("-", " ");
            Log($"{label}: {hexString}", level);
        }

        public static void LogHex(List<byte> data, string label = "Hex Data", LogLevel level = LogLevel.DEBUG)
        {
            if (data == null || data.Count == 0)
            {
                return;
            }

            LogHex(data.ToArray(), label, level);
        }

        public static void LogHex(IEnumerable<byte[]> dataChunks, string label = "Hex Data", LogLevel level = LogLevel.DEBUG)
        {
            if (dataChunks == null)
                return;

            int index = 0;
            foreach (var chunk in dataChunks)
            {
                if (chunk != null && chunk.Length > 0)
                {
                    string chunkLabel = $"{label} #{index++}";
                    LogHex(chunk, chunkLabel, level);
                }
            }
        }

        // Format Message Based on Type
        private static string FormatMessage<T>(T message, LogLevel level, string file, int line)
        {
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string formattedContent;

            if (message is Exception ex)
            {
                formattedContent = $"{ex.Message}\nStackTrace: {ex.StackTrace}";
            }
            else
            {
                formattedContent = message?.ToString() ?? "null";
            }

            string fileName = System.IO.Path.GetFileName(file);

            return $"[{timestamp}] [{level}] ({fileName}:{line}) {formattedContent}";
        }
    }
}
