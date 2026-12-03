using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public static unsafe partial class RmlUiNative
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate int VariableCallback(int operation, int node, IntPtr name, int index, IntPtr value, int* childKind);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_DataModel_BindCustomVariable(IntPtr model, [MarshalAs(UnmanagedType.LPUTF8Str)] string name,
            RmlDataVariableKind rootKind, VariableCallback callback);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void RmlUi_Variable_AddMemberName(IntPtr names, string name);

        // ─────────────────────────────────────────────────────────────────────
        // Data Model
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Context_CreateDataModel(IntPtr context, string name);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Context_CreateDataModelWithOptions(IntPtr context, string name, [MarshalAs(UnmanagedType.I1)] bool allowMissingVariables);

        [LibraryImport(DllName)]
        internal static partial IntPtr RmlUi_DataTypeRegister_Create();

        [LibraryImport(DllName)]
        internal static partial void RmlUi_DataTypeRegister_Destroy(IntPtr registry);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void DataTransformCallback(IntPtr arguments, int count, IntPtr result);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_DataTypeRegister_RegisterTransform(RmlDataTypeRegisterHandle registry,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string name, DataTransformCallback callback);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_DataTransform_GetTypedArgument(IntPtr arguments, int index, out RmlVariantValue value);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_Variant_Read(IntPtr input, out RmlVariantValue value);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_DataTransform_SetTypedResult(IntPtr result, in RmlVariantValue value);

        [LibraryImport(DllName)]
        internal static partial IntPtr RmlUi_DataTransform_GetArgument(IntPtr arguments, int index);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void RmlUi_DataTransform_SetStringResult(IntPtr result, string value);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        internal static partial IntPtr RmlUi_Context_CreateDataModelWithRegistry(IntPtr context, string name,
            [MarshalAs(UnmanagedType.I1)] bool allowMissingVariables, RmlDataTypeRegisterHandle registry);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_DataModel_BindString(IntPtr modelHandle, string name, string initialValue);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_DataModel_BindFloat(IntPtr modelHandle, string name, float initialValue);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_DataModel_BindInt(IntPtr modelHandle, string name, int initialValue);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_DataModel_BindBool(IntPtr modelHandle, string name, [MarshalAs(UnmanagedType.I1)] bool initialValue);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_DataModel_SetString(IntPtr modelHandle, string name, string value);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_DataModel_SetFloat(IntPtr modelHandle, string name, float value);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_DataModel_SetInt(IntPtr modelHandle, string name, int value);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_DataModel_SetBool(IntPtr modelHandle, string name, [MarshalAs(UnmanagedType.I1)] bool value);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_DataModel_GetString(IntPtr modelHandle, string name);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial float RmlUi_DataModel_GetFloat(IntPtr modelHandle, string name);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial int RmlUi_DataModel_GetInt(IntPtr modelHandle, string name);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_DataModel_GetBool(IntPtr modelHandle, string name);

        // Data Model Arrays
        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_DataModel_BindArray(IntPtr modelHandle, string name);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_DataModel_SetArraySize(IntPtr modelHandle, string name, int size);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial int RmlUi_DataModel_GetArraySize(IntPtr modelHandle, string name);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_DataModel_SetArrayItemString(IntPtr modelHandle, string name, int index, string value);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_DataModel_SetArrayItemFloat(IntPtr modelHandle, string name, int index, float value);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_DataModel_SetArrayItemInt(IntPtr modelHandle, string name, int index, int value);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_DataModel_SetArrayItemBool(IntPtr modelHandle, string name, int index, [MarshalAs(UnmanagedType.I1)] bool value);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_DataModel_GetArrayItemString(IntPtr modelHandle, string name, int index);

        [LibraryImport(DllName)]
        public static unsafe partial void RmlUi_DataModel_SetArrayItemsInt(IntPtr modelHandle, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, int* values, int count);

        [LibraryImport(DllName)]
        public static unsafe partial void RmlUi_DataModel_SetArrayItemsFloat(IntPtr modelHandle, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, float* values, int count);

        [LibraryImport(DllName)]
        public static unsafe partial void RmlUi_DataModel_SetArrayItemsBool(IntPtr modelHandle, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, bool* values, int count);

        [LibraryImport(DllName)]
        public static unsafe partial void RmlUi_DataModel_SetArrayItemsString(IntPtr modelHandle, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, IntPtr* values, int count);

        [LibraryImport(DllName)]
        public static unsafe partial void RmlUi_DataModel_GetArrayItemsString(IntPtr modelHandle, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, IntPtr* outValues, int count);


        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_DataModel_DirtyVariable(IntPtr modelHandle, string name);

        [LibraryImport(DllName)] public static partial void RmlUi_DataModel_DirtyAll(IntPtr modelHandle);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void DataModelEventDelegate(IntPtr eventPtr);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void DataModelValueCallback(IntPtr value);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void DataModelEventWithArgumentsCallback(IntPtr eventPtr, IntPtr arguments, int count);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_DataModel_BindFunction(IntPtr model, [MarshalAs(UnmanagedType.LPUTF8Str)] string name,
            DataModelValueCallback getter, DataModelValueCallback? setter);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_DataModel_BindEventWithArguments(IntPtr model, [MarshalAs(UnmanagedType.LPUTF8Str)] string name,
            DataModelEventWithArgumentsCallback callback);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_DataModel_BindEventCallback(IntPtr modelHandle, string name, DataModelEventDelegate callback);

        [LibraryImport(DllName)]
        public static partial void RmlUi_DataModel_Destroy(IntPtr modelHandle);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Context_RemoveDataModel(IntPtr context, string name);
    }
}
