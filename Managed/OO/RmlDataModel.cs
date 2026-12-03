using System;
using System.Collections.Generic;

namespace RmlUiSharp
{
    public partial class RmlDataModel : IDisposable
    {
        private readonly IntPtr _modelHandle;
        private readonly RmlContext _context;

        public string Name { get; }
        public bool IsDisposed { get; private set; }

        private RmlDataTypeRegister? _registry;

        internal RmlDataModel(RmlContext context, string name, IntPtr handle, RmlDataTypeRegister? registry)
        {
            _context = context;
            Name = name;
            _modelHandle = handle;
            _registry = registry;
        }

        private void EnsureNotDisposed()
        {
            if (IsDisposed)
                throw new ObjectDisposedException(nameof(RmlDataModel));
        }

        public void Bind<T>(string propertyName, T initialValue)
        {
            EnsureNotDisposed();
            switch (initialValue)
            {
                case string s:
                    RmlUiNative.RmlUi_DataModel_BindString(_modelHandle, propertyName, s);
                    break;
                case float f:
                    RmlUiNative.RmlUi_DataModel_BindFloat(_modelHandle, propertyName, f);
                    break;
                case int i:
                    RmlUiNative.RmlUi_DataModel_BindInt(_modelHandle, propertyName, i);
                    break;
                case bool b:
                    RmlUiNative.RmlUi_DataModel_BindBool(_modelHandle, propertyName, b);
                    break;
                default:
                    throw new NotSupportedException(
                        $"Type {typeof(T).Name} is not supported for RmlUi binding. " +
                        "Supported types: string, float, int, bool.");
            }
        }

        public T Get<T>(string propertyName)
        {
            EnsureNotDisposed();
            object value = typeof(T) switch
            {
                var t when t == typeof(string) => RmlUiNative.PtrToString(RmlUiNative.RmlUi_DataModel_GetString(_modelHandle, propertyName)) ?? string.Empty,
                var t when t == typeof(float) => RmlUiNative.RmlUi_DataModel_GetFloat(_modelHandle, propertyName),
                var t when t == typeof(int) => RmlUiNative.RmlUi_DataModel_GetInt(_modelHandle, propertyName),
                var t when t == typeof(bool) => RmlUiNative.RmlUi_DataModel_GetBool(_modelHandle, propertyName),
                _ => throw new NotSupportedException(
                    $"Type {typeof(T).Name} is not supported for RmlUi binding. " +
                    "Supported types: string, float, int, bool.")
            };
            return (T)value;
        }

        public void Set<T>(string propertyName, T value)
        {
            EnsureNotDisposed();
            switch (value)
            {
                case string s:
                    RmlUiNative.RmlUi_DataModel_SetString(_modelHandle, propertyName, s);
                    break;
                case float f:
                    RmlUiNative.RmlUi_DataModel_SetFloat(_modelHandle, propertyName, f);
                    break;
                case int i:
                    RmlUiNative.RmlUi_DataModel_SetInt(_modelHandle, propertyName, i);
                    break;
                case bool b:
                    RmlUiNative.RmlUi_DataModel_SetBool(_modelHandle, propertyName, b);
                    break;
                default:
                    throw new NotSupportedException(
                        $"Type {typeof(T).Name} is not supported for RmlUi binding. " +
                        "Supported types: string, float, int, bool.");
            }
            RmlUiNative.RmlUi_DataModel_DirtyVariable(_modelHandle, propertyName);
        }

        public void BindArray(string propertyName)
        {
            EnsureNotDisposed();
            RmlUiNative.RmlUi_DataModel_BindArray(_modelHandle, propertyName);
        }

        public unsafe void SetArray(string propertyName, int[] items)
        {
            EnsureNotDisposed();
            int count = items?.Length ?? 0;
            if (count > 0)
            {
                fixed (int* ptr = items)
                {
                    RmlUiNative.RmlUi_DataModel_SetArrayItemsInt(_modelHandle, propertyName, ptr, count);
                }
            }
            else
            {
                RmlUiNative.RmlUi_DataModel_SetArraySize(_modelHandle, propertyName, 0);
            }
            RmlUiNative.RmlUi_DataModel_DirtyVariable(_modelHandle, propertyName);
        }

        public unsafe void SetArray(string propertyName, float[] items)
        {
            EnsureNotDisposed();
            int count = items?.Length ?? 0;
            if (count > 0)
            {
                fixed (float* ptr = items)
                {
                    RmlUiNative.RmlUi_DataModel_SetArrayItemsFloat(_modelHandle, propertyName, ptr, count);
                }
            }
            else
            {
                RmlUiNative.RmlUi_DataModel_SetArraySize(_modelHandle, propertyName, 0);
            }
            RmlUiNative.RmlUi_DataModel_DirtyVariable(_modelHandle, propertyName);
        }

        public unsafe void SetArray(string propertyName, bool[] items)
        {
            EnsureNotDisposed();
            int count = items?.Length ?? 0;
            if (count > 0)
            {
                fixed (bool* ptr = items)
                {
                    RmlUiNative.RmlUi_DataModel_SetArrayItemsBool(_modelHandle, propertyName, ptr, count);
                }
            }
            else
            {
                RmlUiNative.RmlUi_DataModel_SetArraySize(_modelHandle, propertyName, 0);
            }
            RmlUiNative.RmlUi_DataModel_DirtyVariable(_modelHandle, propertyName);
        }

        public void SetArray(string propertyName, IList<string> items)
        {
            EnsureNotDisposed();
            int count = items?.Count ?? 0;
            if (count > 0)
            {
                int totalBytes = 0;
                for (int i = 0; i < count; i++)
                {
                    string str = items![i] ?? string.Empty;
                    totalBytes += System.Text.Encoding.UTF8.GetByteCount(str) + 1;
                }

                byte[]? rentedBytes = null;
                Span<byte> byteSpan = totalBytes <= 1024
                    ? stackalloc byte[totalBytes]
                    : (rentedBytes = System.Buffers.ArrayPool<byte>.Shared.Rent(totalBytes)).AsSpan(0, totalBytes);

                IntPtr[]? rentedPtrs = null;
                Span<IntPtr> ptrSpan = count <= 128
                    ? stackalloc IntPtr[count]
                    : (rentedPtrs = System.Buffers.ArrayPool<IntPtr>.Shared.Rent(count)).AsSpan(0, count);

                try
                {
                    unsafe
                    {
                        fixed (byte* pBytes = byteSpan)
                        {
                            int offset = 0;
                            for (int i = 0; i < count; i++)
                            {
                                string str = items![i] ?? string.Empty;
                                ptrSpan[i] = (IntPtr)(pBytes + offset);
                                int written = System.Text.Encoding.UTF8.GetBytes(str, byteSpan.Slice(offset));
                                byteSpan[offset + written] = 0;
                                offset += written + 1;
                            }
                            fixed (IntPtr* pPtrs = ptrSpan)
                            {
                                RmlUiNative.RmlUi_DataModel_SetArrayItemsString(_modelHandle, propertyName, pPtrs, count);
                            }
                        }
                    }
                }
                finally
                {
                    if (rentedBytes != null)
                        System.Buffers.ArrayPool<byte>.Shared.Return(rentedBytes);
                    if (rentedPtrs != null)
                        System.Buffers.ArrayPool<IntPtr>.Shared.Return(rentedPtrs);
                }
            }
            else
            {
                RmlUiNative.RmlUi_DataModel_SetArraySize(_modelHandle, propertyName, 0);
            }
            RmlUiNative.RmlUi_DataModel_DirtyVariable(_modelHandle, propertyName);
        }

        public void SetArray(string propertyName, string[] items) => SetArray(propertyName, (IList<string>)items);

        public unsafe string[] GetArray(string propertyName)
        {
            EnsureNotDisposed();
            int count = RmlUiNative.RmlUi_DataModel_GetArraySize(_modelHandle, propertyName);
            if (count == 0) return Array.Empty<string>();

            IntPtr[]? rented = null;
            Span<IntPtr> ptrSpan = count <= 128
                ? stackalloc IntPtr[count]
                : (rented = System.Buffers.ArrayPool<IntPtr>.Shared.Rent(count)).AsSpan(0, count);
            ptrSpan.Clear();

            try
            {
                fixed (IntPtr* pPtrs = ptrSpan)
                {
                    RmlUiNative.RmlUi_DataModel_GetArrayItemsString(_modelHandle, propertyName, pPtrs, count);
                }
                string[] result = new string[count];
                for (int i = 0; i < count; i++)
                {
                    result[i] = ptrSpan[i] != IntPtr.Zero
                        ? System.Runtime.InteropServices.Marshal.PtrToStringUTF8(ptrSpan[i]) ?? string.Empty
                        : string.Empty;
                }
                return result;
            }
            finally
            {
                if (rented != null)
                    System.Buffers.ArrayPool<IntPtr>.Shared.Return(rented);
            }
        }

        public unsafe void SetArraySpan(string propertyName, ReadOnlySpan<int> items)
        {
            EnsureNotDisposed();
            int count = items.Length;
            if (count > 0)
            {
                fixed (int* ptr = items)
                {
                    RmlUiNative.RmlUi_DataModel_SetArrayItemsInt(_modelHandle, propertyName, ptr, count);
                }
            }
            else
            {
                RmlUiNative.RmlUi_DataModel_SetArraySize(_modelHandle, propertyName, 0);
            }
            RmlUiNative.RmlUi_DataModel_DirtyVariable(_modelHandle, propertyName);
        }

        public unsafe void SetArraySpan(string propertyName, ReadOnlySpan<float> items)
        {
            EnsureNotDisposed();
            int count = items.Length;
            if (count > 0)
            {
                fixed (float* ptr = items)
                {
                    RmlUiNative.RmlUi_DataModel_SetArrayItemsFloat(_modelHandle, propertyName, ptr, count);
                }
            }
            else
            {
                RmlUiNative.RmlUi_DataModel_SetArraySize(_modelHandle, propertyName, 0);
            }
            RmlUiNative.RmlUi_DataModel_DirtyVariable(_modelHandle, propertyName);
        }

        public unsafe void SetArraySpan(string propertyName, ReadOnlySpan<bool> items)
        {
            EnsureNotDisposed();
            int count = items.Length;
            if (count > 0)
            {
                fixed (bool* ptr = items)
                {
                    RmlUiNative.RmlUi_DataModel_SetArrayItemsBool(_modelHandle, propertyName, ptr, count);
                }
            }
            else
            {
                RmlUiNative.RmlUi_DataModel_SetArraySize(_modelHandle, propertyName, 0);
            }
            RmlUiNative.RmlUi_DataModel_DirtyVariable(_modelHandle, propertyName);
        }

        public void SetArray<T>(string propertyName, IList<T> items)
        {
            EnsureNotDisposed();
            if (items is int[] intArray) { SetArray(propertyName, intArray); return; }
            if (items is float[] floatArray) { SetArray(propertyName, floatArray); return; }
            if (items is bool[] boolArray) { SetArray(propertyName, boolArray); return; }
            if (items is string[] stringArray) { SetArray(propertyName, stringArray); return; }
            if (items is IList<string> strList) { SetArray(propertyName, strList); return; }

            int count = items?.Count ?? 0;
            if (count == 0)
            {
                RmlUiNative.RmlUi_DataModel_SetArraySize(_modelHandle, propertyName, 0);
                RmlUiNative.RmlUi_DataModel_DirtyVariable(_modelHandle, propertyName);
                return;
            }

            if (typeof(T) == typeof(int))
            {
                int[]? rented = null;
                Span<int> span = count <= 128
                    ? stackalloc int[count]
                    : (rented = System.Buffers.ArrayPool<int>.Shared.Rent(count)).AsSpan(0, count);
                try
                {
                    for (int i = 0; i < count; i++) span[i] = (int)(object)items![i]!;
                    SetArraySpan(propertyName, span);
                }
                finally
                {
                    if (rented != null) System.Buffers.ArrayPool<int>.Shared.Return(rented);
                }
                return;
            }
            if (typeof(T) == typeof(float))
            {
                float[]? rented = null;
                Span<float> span = count <= 128
                    ? stackalloc float[count]
                    : (rented = System.Buffers.ArrayPool<float>.Shared.Rent(count)).AsSpan(0, count);
                try
                {
                    for (int i = 0; i < count; i++) span[i] = (float)(object)items![i]!;
                    SetArraySpan(propertyName, span);
                }
                finally
                {
                    if (rented != null) System.Buffers.ArrayPool<float>.Shared.Return(rented);
                }
                return;
            }
            if (typeof(T) == typeof(bool))
            {
                bool[]? rented = null;
                Span<bool> span = count <= 128
                    ? stackalloc bool[count]
                    : (rented = System.Buffers.ArrayPool<bool>.Shared.Rent(count)).AsSpan(0, count);
                try
                {
                    for (int i = 0; i < count; i++) span[i] = (bool)(object)items![i]!;
                    SetArraySpan(propertyName, span);
                }
                finally
                {
                    if (rented != null) System.Buffers.ArrayPool<bool>.Shared.Return(rented);
                }
                return;
            }

            string[] strArray = new string[count];
            for (int i = 0; i < count; i++)
            {
                var item = items![i];
                strArray[i] = item switch
                {
                    string s => s,
                    float f => f.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    int val => val.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    bool b => b ? "true" : "false",
                    _ => item?.ToString() ?? string.Empty
                };
            }
            SetArray(propertyName, strArray);
        }

        public int GetArraySize(string propertyName)
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_DataModel_GetArraySize(_modelHandle, propertyName);
        }

        public string GetArrayItemString(string propertyName, int index)
        {
            EnsureNotDisposed();
            return RmlUiNative.PtrToString(RmlUiNative.RmlUi_DataModel_GetArrayItemString(_modelHandle, propertyName, index)) ?? string.Empty;
        }

        public void SetArrayItem(string propertyName, int index, string value)
        {
            EnsureNotDisposed();
            RmlUiNative.RmlUi_DataModel_SetArrayItemString(_modelHandle, propertyName, index, value);
            RmlUiNative.RmlUi_DataModel_DirtyVariable(_modelHandle, propertyName);
        }

        public void SetArrayItem(string propertyName, int index, float value)
        {
            EnsureNotDisposed();
            RmlUiNative.RmlUi_DataModel_SetArrayItemFloat(_modelHandle, propertyName, index, value);
            RmlUiNative.RmlUi_DataModel_DirtyVariable(_modelHandle, propertyName);
        }

        public void SetArrayItem(string propertyName, int index, int value)
        {
            EnsureNotDisposed();
            RmlUiNative.RmlUi_DataModel_SetArrayItemInt(_modelHandle, propertyName, index, value);
            RmlUiNative.RmlUi_DataModel_DirtyVariable(_modelHandle, propertyName);
        }

        public void SetArrayItem(string propertyName, int index, bool value)
        {
            EnsureNotDisposed();
            RmlUiNative.RmlUi_DataModel_SetArrayItemBool(_modelHandle, propertyName, index, value);
            RmlUiNative.RmlUi_DataModel_DirtyVariable(_modelHandle, propertyName);
        }

        public void SetArrayItem<T>(string propertyName, int index, T value)
        {
            EnsureNotDisposed();
            switch (value)
            {
                case string s:
                    RmlUiNative.RmlUi_DataModel_SetArrayItemString(_modelHandle, propertyName, index, s);
                    break;
                case float f:
                    RmlUiNative.RmlUi_DataModel_SetArrayItemFloat(_modelHandle, propertyName, index, f);
                    break;
                case int i:
                    RmlUiNative.RmlUi_DataModel_SetArrayItemInt(_modelHandle, propertyName, index, i);
                    break;
                case bool b:
                    RmlUiNative.RmlUi_DataModel_SetArrayItemBool(_modelHandle, propertyName, index, b);
                    break;
                default:
                    throw new NotSupportedException(
                        $"Type {typeof(T).Name} is not supported for RmlUi binding. " +
                        "Supported types: string, float, int, bool.");
            }
            RmlUiNative.RmlUi_DataModel_DirtyVariable(_modelHandle, propertyName);
        }

        public void Dirty(string propertyName)
        {
            EnsureNotDisposed();
            RmlUiNative.RmlUi_DataModel_DirtyVariable(_modelHandle, propertyName);
        }

        private readonly List<Delegate> _bindingCallbacks = new();

        /// <summary>Binds a live managed property. Call Dirty when its value changes outside RmlUi.</summary>
        public bool BindFunction(string name, Func<object?> getter, Action<object?>? setter = null)
        {
            EnsureNotDisposed();
            ArgumentException.ThrowIfNullOrEmpty(name);
            ArgumentNullException.ThrowIfNull(getter);
            RmlUiNative.DataModelValueCallback nativeGet = result => InvokeBinding(name,
                () => RmlVariantValue.WriteResult(result, getter()));
            RmlUiNative.DataModelValueCallback? nativeSet = setter == null ? null : value => InvokeBinding(name, () =>
            {
                if (!RmlUiNative.RmlUi_Variant_Read(value, out var input))
                    throw new NotSupportedException($"Unsupported RmlUi property value of type {input.Type}.");
                setter(input.Box());
            });
            if (!RmlUiNative.RmlUi_DataModel_BindFunction(_modelHandle, name, nativeGet, nativeSet))
                return false;

            _bindingCallbacks.Add(nativeGet);
            if (nativeSet != null) _bindingCallbacks.Add(nativeSet);
            return true;
        }

        public bool BindEvent(string eventName, Action<RmlEvent> handler)
        {
            EnsureNotDisposed();
            if (handler == null) return false;
            RmlUiNative.DataModelEventDelegate callback = eventPtr => DispatchBindingEvent(eventName, eventPtr, handler);
            if (!RmlUiNative.RmlUi_DataModel_BindEventCallback(_modelHandle, eventName, callback))
                return false;

            _bindingCallbacks.Add(callback);
            return true;
        }

        /// <summary>Binds an event expression and copies its explicit arguments into managed values.</summary>
        public bool BindEvent(string eventName, Action<RmlEvent, IReadOnlyList<object?>> handler)
        {
            EnsureNotDisposed();
            ArgumentNullException.ThrowIfNull(handler);
            RmlUiNative.DataModelEventWithArgumentsCallback callback = (eventPtr, arguments, count) =>
                DispatchBindingEvent(eventName, eventPtr, evt => handler(evt, RmlVariantValue.ReadArguments(arguments, count)));
            if (!RmlUiNative.RmlUi_DataModel_BindEventWithArguments(_modelHandle, eventName, callback))
                return false;

            _bindingCallbacks.Add(callback);
            return true;
        }

        private static void DispatchBindingEvent(string name, IntPtr eventPtr, Action<RmlEvent> handler)
        {
            var evt = new RmlEvent(eventPtr);
            try
            {
                InvokeBinding(name, () => handler(evt));
            }
            finally
            {
                evt.Invalidate();
            }
        }

        private static void InvokeBinding(string name, Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("RmlUi data binding '{0}' failed: {1}", name, ex);
            }
        }

        public void DirtyAll()
        {
            EnsureNotDisposed();
            RmlUiNative.RmlUi_DataModel_DirtyAll(_modelHandle);
        }

        public void Dispose()
        {
            if (IsDisposed) return;
            RmlUiNative.RmlUi_Context_RemoveDataModel(_context.Handle, Name);
            RmlUiNative.RmlUi_DataModel_Destroy(_modelHandle);
            _bindingCallbacks.Clear();
            GC.KeepAlive(_registry);
            _registry = null;
            _context.NotifyDataModelDisposed(this);
            IsDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
