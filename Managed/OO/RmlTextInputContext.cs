using System;
using System.Collections.Generic;

namespace RmlUiSharp
{
    /// <summary>Receives focus and lifetime notifications for editable areas in an RmlContext.</summary>
    public class RmlTextInputHandler
    {
        private readonly Dictionary<IntPtr, RmlTextInputContext> _inputs = new();

        public event Action<RmlTextInputContext>? Activated;
        public event Action<RmlTextInputContext>? Deactivated;
        public event Action<RmlTextInputContext>? Destroyed;

        internal void Dispatch(IntPtr handle, int notification)
        {
            try
            {
                if (!_inputs.TryGetValue(handle, out var input))
                {
                    input = new RmlTextInputContext(handle);
                    _inputs.Add(handle, input);
                }

                switch (notification)
                {
                    case 0: Activated?.Invoke(input); break;
                    case 1: Deactivated?.Invoke(input); break;
                    case 2:
                        _inputs.Remove(handle);
                        input.Invalidate();
                        Destroyed?.Invoke(input);
                        break;
                }
            }
            catch (Exception ex)
            {
                // Exceptions cannot cross the native callback boundary.
                System.Diagnostics.Trace.TraceError("RmlUi text input callback failed: {0}", ex);
            }
        }
    }

    /// <summary>A borrowed editable area, valid until its handler receives Destroyed.</summary>
    public sealed class RmlTextInputContext
    {
        private IntPtr _handle;
        internal RmlTextInputContext(IntPtr handle) => _handle = handle;
        public bool IsValid => _handle != IntPtr.Zero;
        internal void Invalidate() => _handle = IntPtr.Zero;

        private IntPtr Handle => IsValid ? _handle : throw new ObjectDisposedException(nameof(RmlTextInputContext));

        public bool TryGetBoundingBox(out (float X, float Y, float Width, float Height) bounds)
        {
            bool success = RmlUiNative.RmlUi_TextInputContext_GetBoundingBox(Handle, out float x, out float y, out float width, out float height);
            bounds = (x, y, width, height);
            return success;
        }

        public (int Start, int End) GetSelectionRange()
        {
            RmlUiNative.RmlUi_TextInputContext_GetSelectionRange(Handle, out int start, out int end);
            return (start, end);
        }

        public void SetSelectionRange(int start, int end) => RmlUiNative.RmlUi_TextInputContext_SetSelectionRange(Handle, start, end);
        public void SetCursorPosition(int position) => RmlUiNative.RmlUi_TextInputContext_SetCursorPosition(Handle, position);
        public void SetText(string text, int start, int end) => RmlUiNative.RmlUi_TextInputContext_SetText(Handle, text, start, end);
        public void SetCompositionRange(int start, int end) => RmlUiNative.RmlUi_TextInputContext_SetCompositionRange(Handle, start, end);
        public void CommitComposition(string text) => RmlUiNative.RmlUi_TextInputContext_CommitComposition(Handle, text);
    }
}
