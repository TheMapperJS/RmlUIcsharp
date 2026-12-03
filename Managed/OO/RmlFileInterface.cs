using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public interface ISchemeFileProvider
    {
        Stream? OpenFile(string path);
    }

    public static class RmlFileInterface
    {
        private static ISchemeFileProvider? _provider;
        private static readonly RmlUiNative.FileCallbacks Callbacks = new()
        {
            openFile = OnOpenFile,
            closeFile = OnCloseFile,
            readFile = OnReadFile,
            seekFile = OnSeekFile,
            tellFile = OnTellFile,
            lengthFile = OnLengthFile
        };

        private static readonly Dictionary<UIntPtr, Stream> _openStreams = new();
        private static ulong _handleCounter = 0;

        public static void SetFileProvider(ISchemeFileProvider? provider)
        {
            _provider = provider;
            RmlUiNative.RmlUi_SetFileCallbacks(provider == null ? default : Callbacks);
        }

        private static UIntPtr OnOpenFile(string path)
        {
            var provider = _provider;
            if (provider == null) return UIntPtr.Zero;
            try
            {
                var stream = provider.OpenFile(path);
                if (stream == null) return UIntPtr.Zero;
                lock (_openStreams)
                {
                    var handle = new UIntPtr(++_handleCounter);
                    _openStreams[handle] = stream;
                    return handle;
                }
            }
            catch (Exception ex)
            {
                RmlLog.Message(RmlLogType.Error, $"Exception in OnOpenFile ({path}): {ex.Message}");
                return UIntPtr.Zero;
            }
        }

        private static void OnCloseFile(UIntPtr fileHandle)
        {
            try
            {
                Stream? stream = null;
                lock (_openStreams)
                {
                    _openStreams.Remove(fileHandle, out stream);
                }
                stream?.Dispose();
            }
            catch (Exception ex)
            {
                RmlLog.Message(RmlLogType.Error, $"Exception in OnCloseFile (Handle: {fileHandle}): {ex.Message}");
            }
        }

        private static unsafe UIntPtr OnReadFile(IntPtr buffer, UIntPtr size, UIntPtr fileHandle)
        {
            Stream? stream;
            lock (_openStreams)
            {
                if (!_openStreams.TryGetValue(fileHandle, out stream)) return UIntPtr.Zero;
            }
            try
            {
                int count = (int)Math.Min(size.ToUInt64(), int.MaxValue);
                var destination = new Span<byte>((void*)buffer, count);
                int read = stream.ReadAtLeast(destination, count, throwOnEndOfStream: false);
                return new UIntPtr((ulong)read);
            }
            catch (Exception ex)
            {
                RmlLog.Message(RmlLogType.Error, $"Exception in OnReadFile (Handle: {fileHandle}): {ex.Message}");
                return UIntPtr.Zero;
            }
        }

        private static bool OnSeekFile(UIntPtr fileHandle, long offset, int origin)
        {
            Stream? stream;
            lock (_openStreams)
            {
                if (!_openStreams.TryGetValue(fileHandle, out stream)) return false;
            }
            try
            {
                SeekOrigin seekOrigin = (SeekOrigin)origin;
                stream.Seek(offset, seekOrigin);
                return true;
            }
            catch (Exception ex)
            {
                RmlLog.Message(RmlLogType.Error, $"Exception in OnSeekFile (Handle: {fileHandle}, Offset: {offset}): {ex.Message}");
                return false;
            }
        }

        private static UIntPtr OnTellFile(UIntPtr fileHandle)
        {
            Stream? stream;
            lock (_openStreams)
            {
                if (!_openStreams.TryGetValue(fileHandle, out stream)) return UIntPtr.Zero;
            }
            try
            {
                return new UIntPtr((ulong)stream.Position);
            }
            catch (Exception ex)
            {
                RmlLog.Message(RmlLogType.Error, $"Exception in OnTellFile (Handle: {fileHandle}): {ex.Message}");
                return UIntPtr.Zero;
            }
        }

        private static UIntPtr OnLengthFile(UIntPtr fileHandle)
        {
            Stream? stream;
            lock (_openStreams)
            {
                if (!_openStreams.TryGetValue(fileHandle, out stream)) return UIntPtr.Zero;
            }
            try
            {
                return new UIntPtr((ulong)stream.Length);
            }
            catch (Exception ex)
            {
                RmlLog.Message(RmlLogType.Error, $"Exception in OnLengthFile (Handle: {fileHandle}): {ex.Message}");
                return UIntPtr.Zero;
            }
        }
    }
}
