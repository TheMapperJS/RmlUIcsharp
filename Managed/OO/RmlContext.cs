using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    /// <summary>
    /// Root object for the RmlUi lifecycle. Owns all RmlDocument and RmlDataModel
    /// instances created against it (class_hierarchy.md §2.1). Disposing it cascades
    /// to every owned document (abstraction_principles.md §1).
    /// </summary>
    public class RmlContext : IDisposable
    {
        internal IntPtr Handle { get; private set; }
        private IntPtr ValidatedHandle
        {
            get { EnsureNotDisposed(); return Handle; }
        }

        public string Name { get; }
        public string ContextName => RmlUiNative.PtrToString(RmlUiNative.RmlUi_Context_GetName(ValidatedHandle)) ?? string.Empty;
        public IntPtr RenderManager => RmlUiNative.RmlUi_Context_GetRenderManager(ValidatedHandle);
        public IntPtr TextInputHandler => RmlUiNative.RmlUi_Context_GetTextInputHandler(ValidatedHandle);
        public void PullDocumentToFront(RmlDocument doc) => RmlUiNative.RmlUi_Context_PullDocumentToFront(ValidatedHandle, doc.Handle);
        public void PushDocumentToBack(RmlDocument doc) => RmlUiNative.RmlUi_Context_PushDocumentToBack(ValidatedHandle, doc.Handle);
        public void SetInstancer(IntPtr instancer) => RmlUiNative.RmlUi_Context_SetInstancer(ValidatedHandle, instancer);

        public int GetNumDataModels() => RmlUiNative.RmlUi_Context_GetNumDataModels(ValidatedHandle);
        /// <summary>
        /// Returns borrowed pointers valid until the next enumeration on this thread.
        /// A constructor also becomes invalid when its model is removed.
        /// </summary>
        public unsafe void GetDataModels(IntPtr[]? outNames, IntPtr[]? outConstructors)
        {
            EnsureNotDisposed();
            int namesLen = outNames?.Length ?? int.MaxValue;
            int ctorsLen = outConstructors?.Length ?? int.MaxValue;
            int maxCount = Math.Min(namesLen, ctorsLen);
            if (maxCount == int.MaxValue || maxCount <= 0) return;
            fixed (IntPtr* pn = outNames, pc = outConstructors) {
                RmlUiNative.RmlUi_Context_GetDataModels(Handle, pn, pc, maxCount);
            }
        }


        public bool IsDisposed { get; private set; }

        private readonly List<RmlDocument> _documents = new();
        private readonly Dictionary<string, RmlDataModel> _dataModels = new();

        internal static readonly Dictionary<IntPtr, RmlContext> ActiveContexts = new();

        /// <summary>
        /// The most recently created/used context. Used by RmlEventDispatcher to
        /// resolve native event callbacks back to a document/element (event_system.md
        /// §3, Step A note: "via a ThreadLocal or Singleton Context").
        /// </summary>
        public static RmlContext? Current { get; private set; }

        public IReadOnlyList<RmlDocument> Documents => _documents;

        private RmlUiNative.TextInputCallback? _textInputCallback;

        private RmlContext(string name, IntPtr handle)
        {
            Name = name;
            Handle = handle;
        }

        /// <summary>
        /// Creates a new RmlUi context, initializing RmlUi if necessary.
        /// </summary>
        public static RmlContext Create(string name, int width, int height) => Create(name, width, height, null);

        public static RmlContext Create(string name, int width, int height, RmlTextInputHandler? textInputHandler)
        {
            if (!RmlUiNative.RmlUi_Initialise())
                throw new RmlUiException("RmlUi_Initialise() failed.");

            RmlCore.EnsureElementLifecycleTracking();

            RmlUiNative.TextInputCallback? callback = textInputHandler == null ? null : textInputHandler.Dispatch;
            var handle = callback == null
                ? RmlUiNative.RmlUi_CreateContext(name, width, height)
                : RmlUiNative.RmlUi_CreateContextWithTextInput(name, width, height, callback);
            if (handle == IntPtr.Zero)
                throw new RmlUiException($"RmlUi_CreateContext('{name}') failed.");

            var context = new RmlContext(name, handle) { _textInputCallback = callback ?? RmlCore.GlobalTextInputCallback };
            ActiveContexts[handle] = context;
            Current = context;
            return context;
        }

        public (int Width, int Height) Dimensions
        {
            get
            {
                EnsureNotDisposed();
                RmlUiNative.RmlUi_Context_GetDimensions(Handle, out int w, out int h);
                return (w, h);
            }
            set
            {
                EnsureNotDisposed();
                RmlUiNative.RmlUi_Context_SetDimensions(Handle, value.Width, value.Height);
            }
        }

        public float DpiRatio
        {
            get { EnsureNotDisposed(); return RmlUiNative.RmlUi_Context_GetDensityIndependentPixelRatio(Handle); }
            set { EnsureNotDisposed(); RmlUiNative.RmlUi_Context_SetDensityIndependentPixelRatio(Handle, value); }
        }

        private void EnsureNotDisposed()
        {
            if (IsDisposed)
                throw new ObjectDisposedException(nameof(RmlContext));
        }

        public RmlDocument CreateDocument(string instancerName = "body")
        {
            EnsureNotDisposed();
            var handle = RmlUiNative.RmlUi_Context_CreateDocument(Handle, instancerName);
            if (handle == IntPtr.Zero)
                throw new RmlUiException($"Failed to create document with instancer '{instancerName}'.");

            var doc = new RmlDocument(this, handle);
            _documents.Add(doc);
            return doc;
        }

        public RmlDocument LoadDocument(string path)
        {
            EnsureNotDisposed();
            var handle = RmlUiNative.RmlUi_Context_LoadDocument(Handle, path);
            if (handle == IntPtr.Zero)
                throw new RmlUiException($"Failed to load document '{path}'.");

            var doc = new RmlDocument(this, handle);
            _documents.Add(doc);
            return doc;
        }

        public void UnloadDocument(RmlDocument document)
        {
            EnsureNotDisposed();
            if (document != null && !document.IsDisposed)
            {
                RmlUiNative.RmlUi_Context_UnloadDocument(Handle, document.Handle);
                document.InvalidateHandle();
                NotifyDocumentDisposed(document);
            }
        }

        public void UnloadAllDocuments()
        {
            EnsureNotDisposed();
            // Since RmlUiNative.RmlUi_Context_UnloadAllDocuments unloads and destroys all documents natively,
            // we should not call Dispose on the wrappers, just invalidate them to avoid double-free.
            foreach (var doc in _documents)
            {
                doc.InvalidateHandle();
            }
            _documents.Clear();
            RmlUiNative.RmlUi_Context_UnloadAllDocuments(Handle);
        }

        public int GetNumDocuments()
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_Context_GetNumDocuments(Handle);
        }

        public RmlDocument? GetDocument(string id)
        {
            EnsureNotDisposed();
            IntPtr handle = RmlUiNative.RmlUi_Context_GetDocument(Handle, id ?? string.Empty);
            if (handle == IntPtr.Zero) return null;
            foreach (var doc in _documents) { if (doc.Handle == handle) return doc; }
            var newDoc = new RmlDocument(this, handle);
            _documents.Add(newDoc);
            return newDoc;
        }
        public RmlDocument? GetDocumentByIndex(int index)
        {
            EnsureNotDisposed();
            var handle = RmlUiNative.RmlUi_Context_GetDocumentByIndex(Handle, index);
            if (handle == IntPtr.Zero) return null;
            foreach (var doc in _documents)
            {
                if (doc.Handle == handle) return doc;
            }
            // If we don't have a managed wrapper for it, create one
            var newDoc = new RmlDocument(this, handle);
            _documents.Add(newDoc);
            return newDoc;
        }

        public RmlDocument LoadDocumentFromMemory(string rml, string? sourceUrl = null)
        {
            EnsureNotDisposed();
            var handle = RmlUiNative.RmlUi_Context_LoadDocumentFromMemory(Handle, rml, sourceUrl);
            if (handle == IntPtr.Zero)
                throw new RmlUiException("Failed to load document from memory.");

            var doc = new RmlDocument(this, handle);
            _documents.Add(doc);
            return doc;
        }

        public RmlDataModel CreateDataModel(string name) => CreateDataModel(name, false);

        public RmlDataModel CreateDataModel(string name, bool allowMissingVariables) =>
            CreateDataModel(name, null, allowMissingVariables);

        public RmlDataModel CreateDataModel(string name, RmlDataTypeRegister? registry, bool allowMissingVariables = false)
        {
            EnsureNotDisposed();
            IntPtr handle;
            if (registry != null)
                handle = RmlUiNative.RmlUi_Context_CreateDataModelWithRegistry(Handle, name, allowMissingVariables, registry.Handle);
            else if (allowMissingVariables)
                handle = RmlUiNative.RmlUi_Context_CreateDataModelWithOptions(Handle, name, true);
            else
                handle = RmlUiNative.RmlUi_Context_CreateDataModel(Handle, name);
            if (handle == IntPtr.Zero)
                throw new RmlUiException($"Failed to create data model '{name}'.");

            var model = new RmlDataModel(this, name, handle, registry);
            _dataModels[name] = model;
            return model;
        }

        public void Update()
        {
            EnsureNotDisposed();
            RmlUiNative.RmlUi_Context_Update(Handle);
        }

        public void Render()
        {
            EnsureNotDisposed();
            RmlUiNative.RmlUi_Context_Render(Handle);
        }

        // ── Input ────────────────────────────────────────────────────────
        // Thin pass-throughs so a host (e.g. a raylib-cs main loop) can drive
        // RmlUi without reaching into RmlUiNative directly.

        public bool ProcessMouseMove(int x, int y, int keyModifierState = 0)
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_Context_ProcessMouseMove(Handle, x, y, keyModifierState);
        }

        public bool ProcessMouseButtonDown(int buttonIndex, int keyModifierState = 0)
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_Context_ProcessMouseButtonDown(Handle, buttonIndex, keyModifierState);
        }

        public bool ProcessMouseButtonUp(int buttonIndex, int keyModifierState = 0)
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_Context_ProcessMouseButtonUp(Handle, buttonIndex, keyModifierState);
        }

        public bool ProcessMouseWheel(float wheelDelta, int keyModifierState = 0)
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_Context_ProcessMouseWheel(Handle, wheelDelta, keyModifierState);
        }

        /// <summary>Processes two-axis wheel input. Returns true when the input may propagate outside RmlUi.</summary>
        public bool ProcessMouseWheel(System.Numerics.Vector2 wheelDelta, int keyModifierState = 0) =>
            RmlUiNative.RmlUi_Context_ProcessMouseWheelVector(ValidatedHandle, wheelDelta.X, wheelDelta.Y, keyModifierState);

        public bool ProcessMouseLeave()
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_Context_ProcessMouseLeave(Handle);
        }

        public bool ProcessKeyDown(int keyIdentifier, int keyModifierState = 0)
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_Context_ProcessKeyDown(Handle, keyIdentifier, keyModifierState);
        }

        public bool ProcessKeyUp(int keyIdentifier, int keyModifierState = 0)
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_Context_ProcessKeyUp(Handle, keyIdentifier, keyModifierState);
        }

        public bool ProcessTextInput(string text)
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_Context_ProcessTextInput(Handle, text);
        }

        public bool ProcessTouchMove(int touchId, float x, float y, int keyModifierState = 0)
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_Context_ProcessTouchMove(Handle, touchId, x, y, keyModifierState);
        }

        public bool ProcessTouchStart(int touchId, float x, float y, int keyModifierState = 0)
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_Context_ProcessTouchStart(Handle, touchId, x, y, keyModifierState);
        }

        public bool ProcessTouchEnd(int touchId, float x, float y, int keyModifierState = 0)
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_Context_ProcessTouchEnd(Handle, touchId, x, y, keyModifierState);
        }

        public unsafe bool ProcessTouchMove(ReadOnlySpan<RmlTouch> touches, int keyModifierState = 0)
        {
            EnsureNotDisposed();
            fixed (RmlTouch* data = touches)
                return RmlUiNative.RmlUi_Context_ProcessTouchMoveBatch(Handle, data, touches.Length, keyModifierState);
        }

        public unsafe bool ProcessTouchStart(ReadOnlySpan<RmlTouch> touches, int keyModifierState = 0)
        {
            EnsureNotDisposed();
            fixed (RmlTouch* data = touches)
                return RmlUiNative.RmlUi_Context_ProcessTouchStartBatch(Handle, data, touches.Length, keyModifierState);
        }

        public unsafe bool ProcessTouchEnd(ReadOnlySpan<RmlTouch> touches, int keyModifierState = 0)
        {
            EnsureNotDisposed();
            fixed (RmlTouch* data = touches)
                return RmlUiNative.RmlUi_Context_ProcessTouchEndBatch(Handle, data, touches.Length, keyModifierState);
        }

        public unsafe bool ProcessTouchCancel(ReadOnlySpan<RmlTouch> touches)
        {
            EnsureNotDisposed();
            fixed (RmlTouch* data = touches)
                return RmlUiNative.RmlUi_Context_ProcessTouchCancelBatch(Handle, data, touches.Length);
        }

        public bool ProcessTouchCancel()
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_Context_ProcessTouchCancel(Handle);
        }

        public void UnfocusDocument(RmlDocument document)
        {
            EnsureNotDisposed();
            if (document != null && !document.IsDisposed)
                RmlUiNative.RmlUi_Context_UnfocusDocument(Handle, document.Handle);
        }

        public void RequestNextUpdate(double delay)
        {
            EnsureNotDisposed();
            RmlUiNative.RmlUi_Context_RequestNextUpdate(Handle, delay);
        }


        public void SetDefaultScrollBehavior(RmlScrollBehavior scrollBehavior, float speedFactor = 1f)
        {
            if (scrollBehavior is < RmlScrollBehavior.Auto or > RmlScrollBehavior.Instant)
                throw new ArgumentOutOfRangeException(nameof(scrollBehavior));
            if (!float.IsFinite(speedFactor) || speedFactor <= 0)
                throw new ArgumentOutOfRangeException(nameof(speedFactor));
            SetDefaultScrollBehavior((int)scrollBehavior, speedFactor);
        }

        public void SetDefaultScrollBehavior(int scrollBehavior, float speedFactor = 1.0f)
        {
            EnsureNotDisposed();
            RmlUiNative.RmlUi_Context_SetDefaultScrollBehavior(Handle, scrollBehavior, speedFactor);
        }

        public double GetNextUpdateDelay()
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_Context_GetNextUpdateDelay(Handle);
        }

        public string? DocumentsBaseTag
        {
            get { EnsureNotDisposed(); return RmlUiNative.PtrToString(RmlUiNative.RmlUi_Context_GetDocumentsBaseTag(Handle)); }
            set { EnsureNotDisposed(); RmlUiNative.RmlUi_Context_SetDocumentsBaseTag(Handle, value ?? "body"); }
        }

        public void EnableMouseCursor(bool enable)
        {
            EnsureNotDisposed();
            RmlUiNative.RmlUi_Context_EnableMouseCursor(Handle, enable);
        }

        public void ActivateTheme(string themeName, bool activate)
        {
            EnsureNotDisposed();
            RmlUiNative.RmlUi_Context_ActivateTheme(Handle, themeName, activate);
        }

        public bool IsThemeActive(string themeName)
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_Context_IsThemeActive(Handle, themeName);
        }

        public bool IsMouseInteracting()
        {
            EnsureNotDisposed();
            return RmlUiNative.RmlUi_Context_IsMouseInteracting(Handle);
        }

        public RmlElement? GetElementAtPoint(float x, float y)
        {
            EnsureNotDisposed();
            IntPtr handle = RmlUiNative.RmlUi_Context_GetElementAtPoint(Handle, x, y);
            if (handle == IntPtr.Zero) return null;
            return ResolveElement(handle);
        }

        public RmlElement? RootElement
        {
            get
            {
                EnsureNotDisposed();
                IntPtr handle = RmlUiNative.RmlUi_Context_GetRootElement(Handle);
                if (handle == IntPtr.Zero) return null;
                return ResolveElement(handle);
            }
        }

        public RmlElement? GetHoverElement()
        {
            EnsureNotDisposed();
            IntPtr handle = RmlUiNative.RmlUi_Context_GetHoverElement(Handle);
            if (handle == IntPtr.Zero) return null;
            return ResolveElement(handle);
        }

        public RmlElement? GetFocusElement()
        {
            EnsureNotDisposed();
            IntPtr handle = RmlUiNative.RmlUi_Context_GetFocusElement(Handle);
            if (handle == IntPtr.Zero) return null;
            return ResolveElement(handle);
        }

        private RmlElement? _rootElement;
        private readonly Dictionary<IntPtr, HashSet<RmlCustomTween>> _elementTweens = new();

        internal void KeepTweenAlive(IntPtr element, RmlCustomTween tween)
        {
            if (!_elementTweens.TryGetValue(element, out var tweens))
            {
                tweens = new HashSet<RmlCustomTween>();
                _elementTweens.Add(element, tweens);
            }

            tweens.Add(tween);
        }

        internal void ReleaseTweens(IntPtr element) => _elementTweens.Remove(element);

        internal RmlDocument? FindDocument(IntPtr handle)
        {
            if (handle == IntPtr.Zero) return null;
            foreach (var document in _documents)
                if (document.Handle == handle && !document.IsDisposed)
                    return document;
            return null;
        }

        internal bool TracksElement(IntPtr handle)
        {
            if (_rootElement?.Handle == handle) return true;
            foreach (var document in _documents)
                if (document.Registry.TryGetByHandle(handle, out _))
                    return true;
            return false;
        }

        internal RmlElement? ResolveElement(IntPtr handle)
        {
            if (handle == IntPtr.Zero || IsDisposed) return null;

            if (handle == RmlUiNative.RmlUi_Context_GetRootElement(Handle))
                return _rootElement ??= new RmlElement(this, handle);

            var owner = RmlUiNative.RmlUi_Element_GetOwnerDocument(handle);
            if (owner != IntPtr.Zero)
                return FindDocument(owner)?.Wrap(handle);

            // Document-created detached elements are tracked by their originating document.
            foreach (var document in _documents)
                if (document.Registry.TryGetByHandle(handle, out var existing))
                    return existing;

            return null;
        }

        internal void NotifyDocumentDisposed(RmlDocument document) => _documents.Remove(document);
        internal void NotifyDataModelDisposed(RmlDataModel model) => _dataModels.Remove(model.Name);

        /// <summary>
        /// Shuts down the context: disposes every owned document and data model,
        /// then destroys the native context (abstraction_principles.md §1: Root Ownership).
        /// </summary>
        public void Dispose()
        {
            if (IsDisposed) return;

            // Copy: Dispose() on each document mutates _documents via NotifyDocumentDisposed.
            foreach (var doc in _documents.ToArray())
                doc.Dispose();

            foreach (var model in new List<RmlDataModel>(_dataModels.Values))
                model.Dispose();

            _rootElement?.Invalidate();
            _rootElement = null;
            ActiveContexts.Remove(Handle);
            RmlUiNative.RmlUi_DestroyContext(Handle);
            _elementTweens.Clear();
            GC.KeepAlive(_textInputCallback);
            _textInputCallback = null;

            if (ReferenceEquals(Current, this))
                Current = null;

            Handle = IntPtr.Zero;
            IsDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}