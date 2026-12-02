using System;

namespace Politanism.Core
{
    public enum LogKind
    {
        Info,
        Success,
        Warn,
        Error,
        Command
    }

    /// <summary>One output bus; every console view listens to it.</summary>
    public static class Log
    {
        public static event Action<string, LogKind> Written;

        public static void Write(string message)
        {
            Write(message, LogKind.Info);
        }

        public static void Write(string message, LogKind kind)
        {
            Action<string, LogKind> handler = Written;
            if (handler != null) handler(message ?? string.Empty, kind);
        }

        public static void Info(string message) { Write(message, LogKind.Info); }
        public static void Success(string message) { Write(message, LogKind.Success); }
        public static void Warn(string message) { Write(message, LogKind.Warn); }
        public static void Error(string message) { Write(message, LogKind.Error); }
        public static void Command(string message) { Write(message, LogKind.Command); }
    }
}
