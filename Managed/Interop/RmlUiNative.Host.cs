using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public static unsafe partial class RmlUiNative
    {
        // ─────────────────────────────────────────────────────────────────────
        // Delegates – SystemInterface callbacks
        // ─────────────────────────────────────────────────────────────────────

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate double GetElapsedTimeDelegate();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate int TranslateStringDelegate(ref IntPtr translated, [MarshalAs(UnmanagedType.LPUTF8Str)] string input);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void JoinPathDelegate(ref IntPtr translatedPath, [MarshalAs(UnmanagedType.LPUTF8Str)] string documentPath, [MarshalAs(UnmanagedType.LPUTF8Str)] string path);


        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public unsafe delegate bool LogMessageDelegate(int logType, byte* message);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void SetClipboardTextDelegate([MarshalAs(UnmanagedType.LPUTF8Str)] string text);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr GetClipboardTextDelegate();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void SetMouseCursorDelegate([MarshalAs(UnmanagedType.LPUTF8Str)] string cursorName);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ActivateKeyboardDelegate(float caretX, float caretY, float lineHeight);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void DeactivateKeyboardDelegate();

        [StructLayout(LayoutKind.Sequential)]
        public struct SystemCallbacks
        {
            public GetElapsedTimeDelegate getElapsedTime;
            public TranslateStringDelegate translateString;
            public JoinPathDelegate joinPath;
            public LogMessageDelegate logMessage;
            public SetClipboardTextDelegate setClipboardText;
            public GetClipboardTextDelegate getClipboardText;
            public SetMouseCursorDelegate setMouseCursor;
            public ActivateKeyboardDelegate activateKeyboard;
            public DeactivateKeyboardDelegate deactivateKeyboard;
        }

        // ─────────────────────────────────────────────────────────────────────
        // Delegates – FileInterface callbacks
        // ─────────────────────────────────────────────────────────────────────

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate UIntPtr OpenFileDelegate([MarshalAs(UnmanagedType.LPUTF8Str)] string path);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void CloseFileDelegate(UIntPtr fileHandle);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate UIntPtr ReadFileDelegate(IntPtr buffer, UIntPtr size, UIntPtr fileHandle);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public delegate bool SeekFileDelegate(UIntPtr fileHandle, long offset, int origin);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate UIntPtr TellFileDelegate(UIntPtr fileHandle);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate UIntPtr LengthFileDelegate(UIntPtr fileHandle);

        [StructLayout(LayoutKind.Sequential)]
        public struct FileCallbacks
        {
            public OpenFileDelegate   openFile;
            public CloseFileDelegate  closeFile;
            public ReadFileDelegate   readFile;
            public SeekFileDelegate   seekFile;
            public TellFileDelegate   tellFile;
            public LengthFileDelegate lengthFile;
        }

        [DllImport(DllName, EntryPoint = "RmlUi_SetSystemCallbacks")]
        private static extern void RmlUi_SetSystemCallbacksNative(SystemCallbacks callbacks);

        private static SystemCallbacks _registeredSystemCallbacks;

        public static void RmlUi_SetSystemCallbacks(SystemCallbacks callbacks)
        {
            RmlUi_SetSystemCallbacksNative(callbacks);
            _registeredSystemCallbacks = callbacks;
        }
        [DllImport(DllName, EntryPoint = "RmlUi_SetFileCallbacks")]
        private static extern void RmlUi_SetFileCallbacksNative(FileCallbacks callbacks);

        private static FileCallbacks _registeredFileCallbacks;

        public static void RmlUi_SetFileCallbacks(FileCallbacks callbacks)
        {
            RmlUi_SetFileCallbacksNative(callbacks);
            _registeredFileCallbacks = callbacks;
        }
    }
}
