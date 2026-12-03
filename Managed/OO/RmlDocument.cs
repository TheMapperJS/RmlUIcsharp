using System.Collections.Generic;
using System;

namespace RmlUiSharp
{
    public enum RmlModalFlag
    {
        None,
        Modal,
        Keep
    }

    public enum RmlFocusFlag
    {
        None,
        Document,
        Keep,
        Auto
    }

    public enum RmlScrollFlag
    {
        None,
        Auto
    }

    public class RmlDocument : IDisposable
    {
        internal IntPtr Handle { get; private set; }
        public RmlContext ParentContext { get; }
        public IntPtr Context => RmlUiNative.RmlUi_Document_GetContext(Handle);
        public void ProcessHeader(IntPtr header) => RmlUiNative.RmlUi_Document_ProcessHeader(Handle, header);
        public IntPtr StyleSheet => RmlUiNative.RmlUi_Document_GetStyleSheet(Handle);
        public IntPtr StyleSheetContainer => RmlUiNative.RmlUi_Document_GetStyleSheetContainer(Handle);
        public void SetStyleSheetContainer(IntPtr styleSheet) => RmlUiNative.RmlUi_Document_SetStyleSheetContainer(Handle, styleSheet);
        public void LoadInlineScript(string content, string sourcePath, int sourceLine) => RmlUiNative.RmlUi_Document_LoadInlineScript(Handle, content, sourcePath, sourceLine);
        public void LoadExternalScript(string sourcePath) => RmlUiNative.RmlUi_Document_LoadExternalScript(Handle, sourcePath);


        internal readonly ElementRegistry Registry = new();

        public bool IsDisposed { get; private set; }

        internal RmlDocument(RmlContext parentContext, IntPtr handle)
        {
            ParentContext = parentContext;
            Handle = handle;
        }

        private void EnsureNotDisposed()
        {
            if (IsDisposed)
                throw new ObjectDisposedException(nameof(RmlDocument));
        }

        public string? Title
        {
            get { EnsureNotDisposed(); return RmlUiNative.PtrToString(RmlUiNative.RmlUi_Document_GetTitle(Handle)); }
            set { EnsureNotDisposed(); RmlUiNative.RmlUi_Document_SetTitle(Handle, value ?? string.Empty); }
        }

        public string? SourceUrl
        {
            get { EnsureNotDisposed(); return RmlUiNative.PtrToString(RmlUiNative.RmlUi_Document_GetSourceURL(Handle)); }
        }

        public bool IsModal
        {
            get { EnsureNotDisposed(); return RmlUiNative.RmlUi_Document_IsModal(Handle); }
        }

        public RmlElement? RootElement
        {
            get
            {
                EnsureNotDisposed();
                return Wrap(Handle);
            }
        }

        public void Show(RmlModalFlag modalFlag = RmlModalFlag.None, RmlFocusFlag focusFlag = RmlFocusFlag.Auto, RmlScrollFlag scrollFlag = RmlScrollFlag.Auto)
        {
            EnsureNotDisposed();
            RmlUiNative.RmlUi_Document_Show(Handle, (int)modalFlag, (int)focusFlag, (int)scrollFlag);
        }
        public void Hide() { EnsureNotDisposed(); RmlUiNative.RmlUi_Document_Hide(Handle); }
        public void PullToFront() { EnsureNotDisposed(); RmlUiNative.RmlUi_Document_PullToFront(Handle); }
        public void PushToBack() { EnsureNotDisposed(); RmlUiNative.RmlUi_Document_PushToBack(Handle); }
        public void Update() { EnsureNotDisposed(); RmlUiNative.RmlUi_Document_UpdateDocument(Handle); }
        public void ReloadStyleSheet() { EnsureNotDisposed(); RmlUiNative.RmlUi_Document_ReloadStyleSheet(Handle); }

        public RmlElement? FindNextTabElement(RmlElement? currentElement, bool forward = true, bool wrapAround = true)
        {
            EnsureNotDisposed();
            IntPtr curHandle = (currentElement != null && currentElement.IsValid) ? currentElement.Handle : IntPtr.Zero;
            IntPtr resHandle = RmlUiNative.RmlUi_Document_FindNextTabElement(Handle, curHandle, forward, wrapAround);
            return resHandle == IntPtr.Zero ? null : Wrap(resHandle);
        }

        public void Load(string rml)
        {
            EnsureNotDisposed();
            var root = RootElement;
            if (root != null) root.InnerRML = rml;
        }

        public RmlElement? GetElementById(string id)
        {
            EnsureNotDisposed();
            return Wrap(RmlUiNative.RmlUi_Document_GetElementById(Handle, id));
        }

        public T? GetElementById<T>(string id) where T : RmlElement
        {
            EnsureNotDisposed();
            var handle = RmlUiNative.RmlUi_Document_GetElementById(Handle, id);
            return WrapAs<T>(handle);
        }

        public RmlElement? QuerySelector(string selector)
        {
            EnsureNotDisposed();
            return Wrap(RmlUiNative.RmlUi_Document_QuerySelector(Handle, selector));
        }

        public T? QuerySelector<T>(string selector) where T : RmlElement
        {
            EnsureNotDisposed();
            var handle = RmlUiNative.RmlUi_Document_QuerySelector(Handle, selector);
            return WrapAs<T>(handle);
        }

        [ThreadStatic]
        private static RmlDocument? t_currentDoc;
        [ThreadStatic]
        private static List<RmlElement>? t_enumResults;

        private static readonly RmlUiNative.ElementEnumCallback s_docElementEnumCallback = (elPtr, _) =>
        {
            try
            {
                if (t_enumResults != null && t_currentDoc != null && elPtr != IntPtr.Zero)
                {
                    var el = t_currentDoc.Wrap(elPtr);
                    if (el != null) t_enumResults.Add(el);
                }
            }
            catch (Exception ex)
            {
                RmlLog.Message(RmlLogType.Error, $"Exception in Document element enumeration callback: {ex.Message}");
            }
        };

        public List<RmlElement> QuerySelectorAll(string selector)
        {
            EnsureNotDisposed();
            var results = new List<RmlElement>();
            t_enumResults = results;
            t_currentDoc = this;
            try
            {
                RmlUiNative.RmlUi_Document_QuerySelectorAll(Handle, selector, s_docElementEnumCallback, IntPtr.Zero);
            }
            finally
            {
                t_currentDoc = null;
                t_enumResults = null;
            }
            return results;
        }

        public List<RmlElement> GetElementsByTagName(string tag)
        {
            EnsureNotDisposed();
            var results = new List<RmlElement>();
            t_enumResults = results;
            t_currentDoc = this;
            try
            {
                RmlUiNative.RmlUi_Document_GetElementsByTagName(Handle, tag, s_docElementEnumCallback, IntPtr.Zero);
            }
            finally
            {
                t_currentDoc = null;
                t_enumResults = null;
            }
            return results;
        }

        public List<RmlElement> GetElementsByClassName(string className)
        {
            EnsureNotDisposed();
            var results = new List<RmlElement>();
            t_enumResults = results;
            t_currentDoc = this;
            try
            {
                RmlUiNative.RmlUi_Document_GetElementsByClassName(Handle, className, s_docElementEnumCallback, IntPtr.Zero);
            }
            finally
            {
                t_currentDoc = null;
                t_enumResults = null;
            }
            return results;
        }

        public RmlElement? CreateElement(string tag)
        {
            EnsureNotDisposed();
            return Wrap(RmlUiNative.RmlUi_Document_CreateElement(Handle, tag));
        }

        public RmlElement? CreateTextNode(string text)
        {
            EnsureNotDisposed();
            return Wrap(RmlUiNative.RmlUi_Document_CreateTextNode(Handle, text));
        }

        internal RmlElement? Wrap(IntPtr elementHandle) =>
            elementHandle == IntPtr.Zero ? null : Registry.GetOrWrap(this, elementHandle);

        internal T? WrapAs<T>(IntPtr elementHandle) where T : RmlElement
        {
            if (elementHandle == IntPtr.Zero) return null;
            if (typeof(T) == typeof(RmlElementInput)) return Registry.GetOrWrapAs(this, elementHandle, (doc, h) => new RmlElementInput(doc, h)) as T;
            if (typeof(T) == typeof(RmlElementSelect)) return Registry.GetOrWrapAs(this, elementHandle, (doc, h) => new RmlElementSelect(doc, h)) as T;
            if (typeof(T) == typeof(RmlElementTabSet)) return Registry.GetOrWrapAs(this, elementHandle, (doc, h) => new RmlElementTabSet(doc, h)) as T;
            if (typeof(T) == typeof(RmlElementForm)) return Registry.GetOrWrapAs(this, elementHandle, (doc, h) => new RmlElementForm(doc, h)) as T;
            if (typeof(T) == typeof(RmlElementTextArea)) return Registry.GetOrWrapAs(this, elementHandle, (doc, h) => new RmlElementTextArea(doc, h)) as T;
            if (typeof(T) == typeof(RmlElementProgress)) return Registry.GetOrWrapAs(this, elementHandle, (doc, h) => new RmlElementProgress(doc, h)) as T;
            if (typeof(T) == typeof(RmlElementText)) return Registry.GetOrWrapAs(this, elementHandle, (doc, h) => new RmlElementText(doc, h)) as T;
            if (typeof(T) == typeof(RmlElementLottie)) return Registry.GetOrWrapAs(this, elementHandle, (doc, h) => new RmlElementLottie(doc, h)) as T;
            if (typeof(T) == typeof(RmlElementSVG)) return Registry.GetOrWrapAs(this, elementHandle, (doc, h) => new RmlElementSVG(doc, h)) as T;
            return Wrap(elementHandle) as T;
        }

        public void Dispose()
        {
            if (IsDisposed) return;

            RmlUiNative.RmlUi_Document_Close(Handle);
            Registry.InvalidateAll();
            ParentContext.NotifyDocumentDisposed(this);

            Handle = IntPtr.Zero;
            IsDisposed = true;
            GC.SuppressFinalize(this);
        }

        internal void InvalidateHandle()
        {
            Handle = IntPtr.Zero;
            IsDisposed = true;
            Registry.InvalidateAll();
            GC.SuppressFinalize(this);
        }
}
}
