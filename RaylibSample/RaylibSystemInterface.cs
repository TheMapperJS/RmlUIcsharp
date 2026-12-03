using System;
using System.Runtime.InteropServices;
using Raylib_cs;
using RmlUiSharp;

namespace RmlUiSharp.Samples.RaylibSample
{
    public static unsafe class RaylibSystemInterface
    {
        // Root delegates in static fields so they are never GC'd
        private static readonly RmlUiNative.GetElapsedTimeDelegate _getElapsedTimeDelegate = () =>
        {
            try { return Raylib.GetTime(); }
            catch { return 0.0; }
        };

        private static readonly RmlUiNative.LogMessageDelegate _logMessageDelegate = LogMessage;

        public static RmlUiNative.SystemCallbacks CreateCallbacks() => new()
        {
            getElapsedTime = _getElapsedTimeDelegate,
            logMessage = _logMessageDelegate,
        };

        private static bool LogMessage(int logType, byte* message)
        {
            try
            {
                var text = Marshal.PtrToStringUTF8((IntPtr)message) ?? string.Empty;
                var type = (RmlLogType)logType;
                var prefix = type is RmlLogType.Error or RmlLogType.Assert ? "[RmlUi ERROR]" : "[RmlUi]";
                Console.WriteLine($"{prefix} {text}");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RaylibSystemInterface] Exception in LogMessage: {ex.Message}");
                return true;
            }
        }
    }
}
