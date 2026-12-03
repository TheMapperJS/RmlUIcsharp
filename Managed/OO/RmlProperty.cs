using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    internal sealed class RmlPropertyHandle : SafeHandle
    {
        internal static readonly RmlPropertyHandle None = new(IntPtr.Zero);

        internal RmlPropertyHandle(IntPtr handle) : base(IntPtr.Zero, true) => SetHandle(handle);

        public override bool IsInvalid => handle == IntPtr.Zero;

        protected override bool ReleaseHandle()
        {
            RmlUiNative.RmlUi_Property_Destroy(handle);
            return true;
        }
    }

    /// <summary>An owned native copy of a single RCSS property, usable until disposed or RmlUi shuts down.</summary>
    public sealed partial class RmlProperty : IDisposable
    {
        private readonly RmlPropertyHandle _handle;
        public byte PropertyId { get; }
        public string Name => RmlUiNative.PtrToString(RmlUiNative.RmlUi_Property_GetName(Handle))
            ?? throw new ObjectDisposedException(nameof(RmlProperty));

        internal RmlPropertyHandle Handle => _handle.IsClosed
            ? throw new ObjectDisposedException(nameof(RmlProperty))
            : _handle;

        internal RmlProperty(IntPtr handle, byte propertyId)
        {
            _handle = new RmlPropertyHandle(handle);
            PropertyId = propertyId;
        }

        /// <summary>Parses a longhand declaration in an initialized RmlUi runtime.</summary>
        public static RmlProperty? Parse(string name, string value)
        {
            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(value);
            var handle = RmlUiNative.RmlUi_Property_Parse(name, value, out byte id);
            return handle == IntPtr.Zero ? null : new RmlProperty(handle, id);
        }

        /// <summary>Parses a longhand or shorthand. The returned properties are owned by the caller.</summary>
        public static IReadOnlyList<RmlProperty>? ParseDeclaration(string name, string value)
        {
            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(value);
            var parsed = new List<RmlProperty>();
            ExceptionDispatchInfo? failure = null;

            bool success = RmlUiNative.RmlUi_Property_ParseDeclaration(name, value, (handle, id) =>
            {
                try
                {
                    // Reserve capacity before adopting the handle. A rejected handle
                    // remains owned by the native parser.
                    parsed.EnsureCapacity(parsed.Count + 1);
                    parsed.Add(new RmlProperty(handle, id));
                    return true;
                }
                catch (Exception ex)
                {
                    failure = ExceptionDispatchInfo.Capture(ex);
                    return false;
                }
            });
            if (success) return parsed;

            foreach (var property in parsed) property.Dispose();
            failure?.Throw();
            return null;
        }

        public string ToRcss() => RmlUiNative.PtrToString(RmlUiNative.RmlUi_Property_ToString(Handle))
            ?? throw new ObjectDisposedException(nameof(RmlProperty));

        public (float Number, int Unit) GetNumericValue()
        {
            if (!RmlUiNative.RmlUi_Property_GetNumericValue(Handle, out float number, out int unit))
                throw new ObjectDisposedException(nameof(RmlProperty));
            return (number, unit);
        }

        public void Dispose() => _handle.Dispose();
    }

    public partial class RmlElement
    {
        /// <summary>Copies an effective or local property so the result survives changes to the element.</summary>
        public RmlProperty? CopyProperty(byte propertyId, bool local = false)
        {
            var copy = RmlUiNative.RmlUi_Element_CopyProperty(ValidatedHandle, propertyId, local);
            return copy == IntPtr.Zero ? null : new RmlProperty(copy, propertyId);
        }

        public bool SetProperty(RmlProperty property)
        {
            ArgumentNullException.ThrowIfNull(property);
            return RmlUiNative.RmlUi_Element_SetParsedProperty(ValidatedHandle, property.Handle);
        }
    }
}
