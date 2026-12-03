using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    internal sealed class RmlEventParametersHandle : SafeHandle
    {
        internal RmlEventParametersHandle() : base(IntPtr.Zero, true) => SetHandle(RmlUiNative.RmlUi_EventParameters_Create());

        public override bool IsInvalid => handle == IntPtr.Zero;

        protected override bool ReleaseHandle()
        {
            RmlUiNative.RmlUi_EventParameters_Destroy(handle);
            return true;
        }

        internal void Set(string name, object? value)
        {
            if (value is not string text)
            {
                Write(name, RmlVariantValue.FromObject(value));
                return;
            }

            var utf8 = Marshal.StringToCoTaskMemUTF8(text);
            try
            {
                Write(name, new RmlVariantValue { Type = 's', Text = utf8 });
            }
            finally
            {
                Marshal.FreeCoTaskMem(utf8);
            }
        }

        private void Write(string name, RmlVariantValue value)
        {
            if (!RmlUiNative.RmlUi_EventParameters_Set(this, name, value))
                throw new RmlUiException($"Could not marshal event parameter '{name}'.");
        }
    }

    public partial class RmlElement
    {
        public bool DispatchEvent(string eventType, IReadOnlyDictionary<string, object?> parameters)
        {
            var element = ValidatedHandle;
            ArgumentException.ThrowIfNullOrEmpty(eventType);
            using var payload = CreateEventParameters(parameters);
            return RmlUiNative.RmlUi_Element_DispatchEventWithParameters(element, eventType, payload);
        }

        public bool DispatchEvent(string eventType, IReadOnlyDictionary<string, object?> parameters, bool interruptible, bool bubbles = true)
        {
            var element = ValidatedHandle;
            ArgumentException.ThrowIfNullOrEmpty(eventType);
            using var payload = CreateEventParameters(parameters);
            return RmlUiNative.RmlUi_Element_DispatchEventWithOptions(element, eventType, payload, interruptible, bubbles);
        }

        /// <summary>Dispatches an event by its ID in the current RmlUi runtime.</summary>
        public bool DispatchEvent(ushort eventId, IReadOnlyDictionary<string, object?> parameters)
        {
            var element = ValidatedHandle;
            using var payload = CreateEventParameters(parameters);
            return RmlUiNative.RmlUi_Element_DispatchEventById(element, eventId, payload);
        }

        private static RmlEventParametersHandle CreateEventParameters(IReadOnlyDictionary<string, object?> parameters)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            var payload = new RmlEventParametersHandle();
            try
            {
                if (payload.IsInvalid) throw new RmlUiException("Could not allocate native event parameters.");
                foreach (var (key, value) in parameters)
                {
                    ArgumentException.ThrowIfNullOrEmpty(key);
                    payload.Set(key, value);
                }
                return payload;
            }
            catch
            {
                payload.Dispose();
                throw;
            }
        }
    }
}
