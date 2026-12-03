using System;
using System.Collections.Generic;

namespace RmlUiSharp
{
    [Flags]
    public enum RmlPluginEventClasses
    {
        Basic = 1,
        Document = 2,
        Element = 4,
        DataModel = 8,
        All = Basic | Document | Element | DataModel
    }

    public enum RmlPluginNotification
    {
        Initialise,
        Shutdown,
        ContextCreate,
        ContextDestroy,
        DocumentOpen,
        DocumentLoad,
        DocumentUnload,
        ElementCreate,
        ElementDestroy,
        DataModelCreate,
        DataModelDestroy
    }

    /// <summary>
    /// A native lifecycle notification. Subject is a borrowed pointer valid only during the
    /// callback. Detail contains the document path or model name when supplied by RmlUi.
    /// </summary>
    public readonly record struct RmlPluginEvent(RmlPluginNotification Notification, IntPtr Subject, string? Detail);

    /// <summary>A plugin registration. Dispose it to unregister and release its callback.</summary>
    public sealed class RmlPlugin : IDisposable
    {
        private static readonly Dictionary<IntPtr, RmlPlugin> Registrations = new();
        private static int _callbackDepth;
        private RmlUiNative.PluginCallback? _nativeCallback;
        private IntPtr _handle;

        private RmlPlugin(Action<RmlPluginEvent> callback)
        {
            _nativeCallback = (notification, subject, detail) =>
            {
                _callbackDepth++;
                try
                {
                    callback(new RmlPluginEvent(notification, subject, RmlUiNative.PtrToString(detail)));
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("RmlUi plugin callback failed: {0}", ex);
                }
                finally
                {
                    _callbackDepth--;
                }
            };
        }

        internal static RmlPlugin Register(RmlPluginEventClasses eventClasses, Action<RmlPluginEvent> callback)
        {
            ArgumentNullException.ThrowIfNull(callback);
            EnsureOutsideCallback();

            var plugin = new RmlPlugin(callback);
            plugin._handle = RmlUiNative.RmlUi_RegisterPlugin(eventClasses, plugin._nativeCallback!);
            if (plugin._handle == IntPtr.Zero)
                throw new RmlUiException("Could not register the RmlUi plugin.");

            Registrations.Add(plugin._handle, plugin);
            return plugin;
        }

        public void Dispose()
        {
            if (_handle == IntPtr.Zero) return;
            EnsureOutsideCallback();
            if (!RmlUiNative.RmlUi_UnregisterPlugin(_handle))
                throw new RmlUiException("Could not unregister the RmlUi plugin.");

            Registrations.Remove(_handle);
            _handle = IntPtr.Zero;
            _nativeCallback = null;
        }

        internal static void DisposeRegistrations()
        {
            foreach (var plugin in new List<RmlPlugin>(Registrations.Values))
                plugin.Dispose();
        }

        internal static void EnsureOutsideCallback()
        {
            if (_callbackDepth != 0)
                throw new InvalidOperationException("Plugin registration and RmlUi shutdown cannot change during a plugin callback.");
        }
    }
}
