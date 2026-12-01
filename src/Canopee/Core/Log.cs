using System;
using BepInEx.Logging;

namespace Canopee.Core
{
    internal static class Log
    {
        public static ManualLogSource Source;

        public static void Info(string s) { if (Source != null) Source.LogInfo(s); }
        public static void Warn(string s) { if (Source != null) Source.LogWarning(s); }
        public static void Error(string s) { if (Source != null) Source.LogError(s); }
        public static void Error(string where, Exception e) { if (Source != null) Source.LogError(where + " : " + e); }
    }
}
