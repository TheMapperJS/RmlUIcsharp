using System;
using System.Collections.Generic;

namespace RmlUiSharp
{
    public class RmlUiException : Exception
    {
        public RmlUiException(string message) : base(message) { }
        public RmlUiException(string message, Exception inner) : base(message, inner) { }
    }

    public class RmlUiEventArgs : EventArgs
    {
        public string EventType { get; }
        public string TargetId { get; }
        public RmlEvent? Event { get; }

        public RmlUiEventArgs(string eventType, string targetId, RmlEvent? rmlEvent = null)
        {
            EventType = eventType;
            TargetId = targetId;
            Event = rmlEvent;
        }
    }

    public enum RmlLogType
    {
        Always = 0,
        Error = 1,
        Assert = 2,
        Warning = 3,
        Info = 4,
        Debug = 5
    }

    public static class RmlLog
    {
        public static void Message(RmlLogType type, string message)
        {
            RmlUiNative.RmlUi_Log_Message((int)type, message ?? string.Empty);
        }

        /// <summary>Reports a parse error. Use a negative line number when the line is unknown.</summary>
        public static void ParseError(string filename, int lineNumber, string message)
        {
            ArgumentNullException.ThrowIfNull(filename);
            RmlUiNative.RmlUi_Log_ParseError(filename, lineNumber, message ?? string.Empty);
        }
    }

    public static class RmlPlugins
    {
        public static void InitialiseLottie() => RmlUiNative.RmlUi_Lottie_Initialise();
        public static void InitialiseSVG() => RmlUiNative.RmlUi_SVG_Initialise();
        public static void InitialiseLua() => RmlUiNative.RmlUi_Lua_Initialise();
    }

    public static class RmlDebugger
    {
        public static bool Initialise(RmlContext context) => RmlUiNative.RmlUi_Debugger_Initialise(context.Handle);
        public static void Shutdown() => RmlUiNative.RmlUi_Debugger_Shutdown();
        public static void SetContext(RmlContext context) => RmlUiNative.RmlUi_Debugger_SetContext(context.Handle);
        /// <summary>Changes the debug target. Pass null to clear the current target.</summary>
        public static bool TrySetContext(RmlContext? context)
        {
            if (context?.IsDisposed == true) throw new ObjectDisposedException(nameof(context));
            return RmlUiNative.RmlUi_Debugger_TrySetContext(context?.Handle ?? IntPtr.Zero);
        }
        public static void SetVisible(bool visible) => RmlUiNative.RmlUi_Debugger_SetVisible(visible);
        public static bool IsVisible => RmlUiNative.RmlUi_Debugger_IsVisible();
    }

    public enum RmlDefaultActionPhase
    {
        None = 0,
        Target = 2,
        TargetAndBubble = 6
    }

    /// <summary>An RCSS gradient stop with its premultiplied RGBA color.</summary>
    public readonly record struct RmlRenderColorStop(float Position, uint Unit, RmlColourB PremultipliedColor);

    public static class RmlCore
    {
        private static RmlPlugin? _elementLifecyclePlugin;

        internal static void EnsureElementLifecycleTracking()
        {
            _elementLifecyclePlugin ??= RegisterPlugin(RmlPluginEventClasses.Element, notification =>
            {
                if (notification.Notification != RmlPluginNotification.ElementDestroy) return;
                foreach (var context in RmlContext.ActiveContexts.Values)
                {
                    context.ReleaseTweens(notification.Subject);
                    foreach (var document in context.Documents)
                        document.Registry.InvalidateHandle(notification.Subject);
                }
            });
        }

        internal static RmlUiNative.TextInputCallback? GlobalTextInputCallback { get; private set; }
        public static RmlTextInputHandler? GlobalTextInputHandler { get; private set; }
        public static IntPtr NativeTextInputHandler => RmlUiNative.RmlUi_GetTextInputHandler();

        /// <summary>Sets the default for new contexts. Existing contexts keep their assigned handler.</summary>
        public static void SetTextInputHandler(RmlTextInputHandler? handler)
        {
            RmlUiNative.TextInputCallback? callback = handler == null ? null : handler.Dispatch;
            if (!RmlUiNative.RmlUi_SetTextInputHandler(callback))
                throw new RmlUiException("Could not register the global RmlUi text input handler.");

            GlobalTextInputCallback = callback;
            GlobalTextInputHandler = handler;
        }

        public static string Version => RmlUiNative.PtrToString(RmlUiNative.RmlUi_GetVersion()) ?? string.Empty;

        /// <summary>Sets advanced callbacks. Release resources owned by the old callbacks before replacing them.</summary>
        public static void SetAdvancedRenderCallbacks(RmlUiNative.AdvancedRenderCallbacks callbacks) =>
            RmlUiNative.RmlUi_SetAdvancedRenderCallbacks(callbacks);

        /// <summary>Copies the parameter dictionary supplied to a filter or shader compilation callback.</summary>
        public static IReadOnlyDictionary<string, object?> CopyRenderParameters(IntPtr parameters) =>
            RmlVariantValue.CopyDictionary(parameters);

        public static void SetRenderCallbacks(RmlUiNative.RenderCallbacks callbacks) =>
            RmlUiNative.RmlUi_SetRenderCallbacks(callbacks);

        public static void SetSystemCallbacks(RmlUiNative.SystemCallbacks callbacks) =>
            RmlUiNative.RmlUi_SetSystemCallbacks(callbacks);

        /// <summary>Installs a custom engine for the next runtime. Pass null to restore FreeType.</summary>
        public static void SetFontEngine(RmlFontEngine? engine) => RmlFontEngine.SetEngine(engine);

        public static bool LoadFontFace(string filePath) =>
            RmlUiNative.RmlUi_LoadFontFace(filePath);

        public static bool LoadFontFace(string filePath, bool isFallback, int weight = 0, int faceIndex = 0) =>
            RmlUiNative.RmlUi_LoadFontFaceWithOptions(filePath, isFallback, weight, faceIndex);

        public static bool LoadFontFace(string filePath, string family, bool italic = false, int weight = 0, bool isFallback = false, int faceIndex = 0) =>
            RmlUiNative.RmlUi_LoadFontFaceWithFamily(filePath, family, italic, weight, isFallback, faceIndex);

        public static unsafe bool LoadFontFaceFromMemory(ReadOnlySpan<byte> data, string family, bool isFallback = false)
        {
            if (data.IsEmpty) return false;
            fixed (byte* source = data)
                return RmlUiNative.RmlUi_LoadFontFaceFromMemory((IntPtr)source, data.Length, family, isFallback);
        }

        public static unsafe bool LoadFontFaceFromMemory(ReadOnlySpan<byte> data, string family, bool italic, int weight,
            bool isFallback = false, int faceIndex = 0)
        {
            if (data.IsEmpty) return false;
            fixed (byte* source = data)
                return RmlUiNative.RmlUi_LoadFontFaceFromMemoryWithOptions((IntPtr)source, data.Length, family,
                    italic, weight, isFallback, faceIndex);
        }

        public static bool LoadFontFaceFromMemory(byte[] data, string family, bool isFallback = false)
        {
            if (data == null) return false;
            return LoadFontFaceFromMemory(new ReadOnlySpan<byte>(data), family, isFallback);
        }

        public static void Shutdown()
        {
            RmlPlugin.EnsureOutsideCallback();
            foreach (var context in new System.Collections.Generic.List<RmlContext>(RmlContext.ActiveContexts.Values))
                context.Dispose();
            RmlUiNative.RmlUi_Shutdown();
            RmlDecoratorManager.ClearRegistrations();
            RmlCustomFontEffect.ClearRegistrations();
            RmlPlugin.DisposeRegistrations();
            _elementLifecyclePlugin = null;
        }

        public static RmlPlugin RegisterPlugin(RmlPluginEventClasses eventClasses, Action<RmlPluginEvent> callback) =>
            RmlPlugin.Register(eventClasses, callback);

        public static int ContextCount => RmlUiNative.RmlUi_GetNumContexts();

        public static RmlContext? GetContext(string name) =>
            RmlContext.ActiveContexts.GetValueOrDefault(RmlUiNative.RmlUi_GetContextByName(name));

        public static RmlContext? GetContext(int index) =>
            RmlContext.ActiveContexts.GetValueOrDefault(RmlUiNative.RmlUi_GetContextByIndex(index));

        public static ushort RegisterEventType(string type, bool interruptible, bool bubbles,
            RmlDefaultActionPhase defaultActionPhase = RmlDefaultActionPhase.None)
        {
            if (!RmlUiNative.RmlUi_Initialise())
                throw new RmlUiException("RmlUi_Initialise() failed.");
            return RmlUiNative.RmlUi_RegisterEventType(type, interruptible, bubbles, defaultActionPhase);
        }

        public static string[] GetTextureSourceList()
        {
            var sources = new List<string>();
            RmlUiNative.RmlUi_GetTextureSourceList(source => sources.Add(RmlUiNative.PtrToString(source) ?? string.Empty));
            return sources.ToArray();
        }

        public static bool ReleaseTexture(string source) => RmlUiNative.RmlUi_ReleaseTexture(source);

        /// <summary>Releases render managers unused by contexts. Release any resources referencing them first.</summary>
        public static void ReleaseRenderManagers() => RmlUiNative.RmlUi_ReleaseRenderManagers();

        public static void ReleaseTextures() => RmlUiNative.RmlUi_ReleaseTextures();

        public static void ReleaseCompiledGeometry() => RmlUiNative.RmlUi_ReleaseCompiledGeometry();

        public static void ReleaseFontResources() => RmlUiNative.RmlUi_ReleaseFontResources();
    }
}
