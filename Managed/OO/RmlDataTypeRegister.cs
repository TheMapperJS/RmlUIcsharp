using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public readonly record struct RmlColourF(float Red, float Green, float Blue, float Alpha);
    public readonly record struct RmlColourB(byte Red, byte Green, byte Blue, byte Alpha);

    [StructLayout(LayoutKind.Sequential)]
    internal struct RmlVariantValue
    {
        public int Type;
        public ulong Integer;
        public double X, Y, Z, W;
        public IntPtr Text;

        internal readonly object? Box()
        {
            return Type switch
            {
                '-' => null,
                'B' => Integer != 0,
                'b' => (byte)Integer,
                'c' => (char)Integer,
                'i' => unchecked((int)Integer),
                'I' => unchecked((long)Integer),
                'u' => (uint)Integer,
                'U' => Integer,
                'f' => (float)X,
                'd' => X,
                's' => RmlUiNative.PtrToString(Text),
                '2' => new Vector2((float)X, (float)Y),
                '3' => new Vector3((float)X, (float)Y, (float)Z),
                '4' => new Vector4((float)X, (float)Y, (float)Z, (float)W),
                'g' => new RmlColourF((float)X, (float)Y, (float)Z, (float)W),
                'h' => new RmlColourB((byte)X, (byte)Y, (byte)Z, (byte)W),
                _ => throw new NotSupportedException($"Unsupported RmlUi variant type {Type}.")
            };
        }

        internal static IReadOnlyDictionary<string, object?> CopyDictionary(IntPtr parameters)
        {
            var copy = new Dictionary<string, object?>(StringComparer.Ordinal);
            Exception? failure = null;
            RmlUiNative.RmlUi_RenderEffect_EnumerateParameters(parameters, (name, variant) =>
            {
                if (failure != null) return;
                try
                {
                    string key = RmlUiNative.PtrToString(name) ?? string.Empty;
                    if (RmlUiNative.RmlUi_Variant_Read(variant, out var value))
                        copy.Add(key, value.Box());
                    else if (value.Type == 'C')
                    {
                        var stops = new List<RmlRenderColorStop>();
                        RmlUiNative.RmlUi_RenderEffect_EnumerateColorStops(variant, (position, unit, r, g, b, a) =>
                            stops.Add(new RmlRenderColorStop(position, unit, new RmlColourB(r, g, b, a))));
                        copy.Add(key, stops.ToArray());
                    }
                    else
                        failure = new NotSupportedException($"Unsupported RmlUi parameter '{key}' of type {value.Type}.");
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
            });
            if (failure != null) throw failure;
            return copy;
        }

        internal static object?[] ReadArguments(IntPtr arguments, int count)
        {
            var values = new object?[count];
            for (int i = 0; i < count; i++)
            {
                if (!RmlUiNative.RmlUi_DataTransform_GetTypedArgument(arguments, i, out var value))
                    throw new NotSupportedException($"Unsupported RmlUi argument {i} of type {value.Type}.");
                values[i] = value.Box();
            }
            return values;
        }

        internal static void WriteResult(IntPtr destination, object? value)
        {
            if (value is string text)
                RmlUiNative.RmlUi_DataTransform_SetStringResult(destination, text);
            else if (!RmlUiNative.RmlUi_DataTransform_SetTypedResult(destination, FromObject(value)))
                throw new RmlUiException("Could not marshal the data-model value.");
        }

        internal static RmlVariantValue FromObject(object? value) => value switch
        {
            null => new() { Type = '-' },
            bool b => new() { Type = 'B', Integer = b ? 1UL : 0UL },
            byte b => new() { Type = 'b', Integer = b },
            char c when c <= byte.MaxValue => new() { Type = 'c', Integer = c },
            int n => new() { Type = 'i', Integer = unchecked((ulong)n) },
            long n => new() { Type = 'I', Integer = unchecked((ulong)n) },
            uint n => new() { Type = 'u', Integer = n },
            ulong n => new() { Type = 'U', Integer = n },
            float n => new() { Type = 'f', X = n },
            double n => new() { Type = 'd', X = n },
            Vector2 v => new() { Type = '2', X = v.X, Y = v.Y },
            Vector3 v => new() { Type = '3', X = v.X, Y = v.Y, Z = v.Z },
            Vector4 v => new() { Type = '4', X = v.X, Y = v.Y, Z = v.Z, W = v.W },
            RmlColourF c => new() { Type = 'g', X = c.Red, Y = c.Green, Z = c.Blue, W = c.Alpha },
            RmlColourB c => new() { Type = 'h', X = c.Red, Y = c.Green, Z = c.Blue, W = c.Alpha },
            _ => throw new NotSupportedException($"Unsupported transform result type {value.GetType()}.")
        };
    }

    internal sealed class RmlDataTypeRegisterHandle : SafeHandle
    {
        internal RmlDataTypeRegisterHandle(IntPtr handle) : base(IntPtr.Zero, true) => SetHandle(handle);
        public override bool IsInvalid => handle == IntPtr.Zero;

        protected override bool ReleaseHandle()
        {
            RmlUiNative.RmlUi_DataTypeRegister_Destroy(handle);
            return true;
        }
    }

    /// <summary>A registry that can be shared by data models in multiple contexts.</summary>
    public sealed class RmlDataTypeRegister : IDisposable
    {
        private readonly RmlDataTypeRegisterHandle _handle = new(RmlUiNative.RmlUi_DataTypeRegister_Create());
        private readonly Dictionary<string, RmlUiNative.DataTransformCallback> _transforms = new(StringComparer.Ordinal);

        public RmlDataTypeRegister()
        {
            if (_handle.IsInvalid)
                throw new RmlUiException("Could not create an RmlUi data type registry.");
        }

        internal RmlDataTypeRegisterHandle Handle => _handle.IsClosed
            ? throw new ObjectDisposedException(nameof(RmlDataTypeRegister))
            : _handle;

        /// <summary>Registers a transform whose arguments are converted to strings by RmlUi.</summary>
        public void RegisterStringTransform(string name, Func<IReadOnlyList<string>, string> transform)
        {
            ArgumentNullException.ThrowIfNull(transform);
            Register(name, (arguments, count, result) =>
            {
                var values = new string[count];
                for (int i = 0; i < count; i++)
                    values[i] = RmlUiNative.PtrToString(RmlUiNative.RmlUi_DataTransform_GetArgument(arguments, i)) ?? string.Empty;
                RmlUiNative.RmlUi_DataTransform_SetStringResult(result, transform(values));
            });
        }

        /// <summary>
        /// Registers a transform that preserves scalar, string, vector, and colour values.
        /// An unsupported value or callback exception produces an empty RmlUi value and a trace diagnostic.
        /// </summary>
        public void RegisterTransform(string name, Func<IReadOnlyList<object?>, object?> transform)
        {
            ArgumentNullException.ThrowIfNull(transform);
            Register(name, (arguments, count, result) =>
            {
                RmlVariantValue.WriteResult(result, transform(RmlVariantValue.ReadArguments(arguments, count)));
            });
        }

        private void Register(string name, RmlUiNative.DataTransformCallback transform)
        {
            ArgumentException.ThrowIfNullOrEmpty(name);
            var handle = Handle;
            RmlUiNative.DataTransformCallback callback = (arguments, count, result) =>
            {
                try
                {
                    transform(arguments, count, result);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("RmlUi data transform failed: {0}", ex);
                }
            };
            if (!_transforms.TryAdd(name, callback))
                throw new ArgumentException($"A transform named '{name}' already exists.", nameof(name));
            if (RmlUiNative.RmlUi_DataTypeRegister_RegisterTransform(handle, name, callback))
                return;

            _transforms.Remove(name);
            throw new RmlUiException($"Could not register transform '{name}'.");
        }

        /// <summary>Releases this registry handle. Existing models retain their registrations.</summary>
        public void Dispose() => _handle.Dispose();
    }
}
