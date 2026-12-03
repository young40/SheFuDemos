using Godot;
using Shefu;

namespace Flower
{
    /// <summary>
    /// 游戏日志（对标 UnityGameFramework.Runtime.Log）。
    /// </summary>
    public static class Log
    {
        public static void Debug(string message)
        {
            GameFrameworkLog.LogDebug(message);
        }

        public static void Debug(string format, params object[] args)
        {
            GameFrameworkLog.LogDebug(string.Format(format, args));
        }

        public static void Info(string message)
        {
            GameFrameworkLog.LogInfo(message);
        }

        public static void Info(string format, params object[] args)
        {
            GameFrameworkLog.LogInfo(string.Format(format, args));
        }

        public static void Warning(string message)
        {
            GameFrameworkLog.LogWarning(message);
        }

        public static void Warning(string format, params object[] args)
        {
            GameFrameworkLog.LogWarning(string.Format(format, args));
        }

        public static void Error(string message)
        {
            GameFrameworkLog.LogError(message);
            GD.PrintErr(message);
        }

        public static void Error(string format, params object[] args)
        {
            string message = string.Format(format, args);
            GameFrameworkLog.LogError(message);
            GD.PrintErr(message);
        }

        public static void Fatal(string message)
        {
            GameFrameworkLog.LogFatal(message);
            GD.PrintErr(message);
        }

        public static void Fatal(string format, params object[] args)
        {
            string message = string.Format(format, args);
            GameFrameworkLog.LogFatal(message);
            GD.PrintErr(message);
        }
    }
}
