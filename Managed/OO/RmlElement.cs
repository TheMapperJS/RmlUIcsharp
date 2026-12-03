using System;
using System.Collections.Generic;

namespace RmlUiSharp
{
    public partial class RmlElement
    {
        internal IntPtr Handle { get; private set; }
        public RmlDocument? ParentDocument { get; }
        public RmlContext ParentContext { get; }

        private protected RmlDocument RequireDocument() => ParentDocument
            ?? throw new InvalidOperationException("Manage documents under the context root through RmlContext.");

        private bool _valid = true;

        internal RmlElement(RmlDocument parentDocument, IntPtr handle) : this(parentDocument.ParentContext, handle)
        {
            ParentDocument = parentDocument;
        }

        internal RmlElement(RmlContext parentContext, IntPtr handle)
        {
            ParentContext = parentContext;
            Handle = handle;
        }

        public bool IsValid => _valid && Handle != IntPtr.Zero && !ParentContext.IsDisposed && ParentDocument?.IsDisposed != true;

        internal void Invalidate()
        {
            _valid = false;
            Handle = IntPtr.Zero;
        }

        private protected void EnsureValid()
        {
            if (!IsValid)
                throw new ObjectDisposedException(nameof(RmlElement), "This element's owning document has been disposed or the element was removed from the DOM.");
        }

        private protected IntPtr ValidatedHandle
        {
            get { EnsureValid(); return Handle; }
        }

        // ── Identity ─────────────────────────────────────────────────────

        public string? Id
        {
            get { EnsureValid(); return RmlUiNative.PtrToString(RmlUiNative.RmlUi_Element_GetId(Handle)); }
            set
            {
                EnsureValid();
                string? oldId = Id;
                RmlUiNative.RmlUi_Element_SetId(Handle, value ?? string.Empty);
                ParentDocument?.Registry.UpdateId(this, oldId, value);
            }
        }

        public RmlElement? Clone()
        {
            EnsureValid();
            var document = RequireDocument();
            IntPtr clonedHandle = RmlUiNative.RmlUi_Element_Clone(Handle);
            return document.Wrap(clonedHandle);
        }

        public string? GetAddress(bool includePseudoClasses = false, bool includeParents = true)
        {
            EnsureValid();
            return RmlUiNative.PtrToString(RmlUiNative.RmlUi_Element_GetAddress(Handle, includePseudoClasses, includeParents));
        }

        public string? TagName
        {
            get { EnsureValid(); return RmlUiNative.PtrToString(RmlUiNative.RmlUi_Element_GetTagName(Handle)); }
        }

        // ── Classes ──────────────────────────────────────────────────────

        public string? ClassNames
        {
            get { EnsureValid(); return RmlUiNative.PtrToString(RmlUiNative.RmlUi_Element_GetClassNames(Handle)); }
            set { EnsureValid(); RmlUiNative.RmlUi_Element_SetClassNames(Handle, value ?? string.Empty); }
        }

        public void SetClass(string className, bool active)
        {
            EnsureValid();
            RmlUiNative.RmlUi_Element_SetClass(Handle, className, active);
        }

        [ThreadStatic]
        private static List<string>? t_enumStringResults;

        private static readonly RmlUiNative.ElementEnumCallback s_activePseudoClassesCallback = (strPtr, _) =>
        {
            try
            {
                if (t_enumStringResults != null && strPtr != IntPtr.Zero)
                {
                    string? pc = RmlUiNative.PtrToString(strPtr);
                    if (!string.IsNullOrEmpty(pc)) t_enumStringResults.Add(pc);
                }
            }
            catch (Exception ex)
            {
                RmlLog.Message(RmlLogType.Error, $"Exception in ActivePseudoClasses callback: {ex.Message}");
            }
        };

        public List<string> ActivePseudoClasses
        {
            get
            {
                EnsureValid();
                var results = new List<string>();
                t_enumStringResults = results;
                try
                {
                    RmlUiNative.RmlUi_Element_GetActivePseudoClasses(Handle, s_activePseudoClassesCallback, IntPtr.Zero);
                }
                finally
                {
                    t_enumStringResults = null;
                }
                return results;
            }
        }

        public bool IsClassSet(string className)
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_IsClassSet(Handle, className);
        }

        public void SetPseudoClass(string pseudoClass, bool active)
        {
            EnsureValid();
            RmlUiNative.RmlUi_Element_SetPseudoClass(Handle, pseudoClass, active);
        }

        public bool IsPseudoClassSet(string pseudoClass)
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_IsPseudoClassSet(Handle, pseudoClass);
        }

        // ── Attributes ───────────────────────────────────────────────────

        public void SetAttribute(string name, string value)
        {
            EnsureValid();
            bool isId = string.Equals(name, "id", StringComparison.OrdinalIgnoreCase);
            string? oldId = isId ? Id : null;
            RmlUiNative.RmlUi_Element_SetAttribute(Handle, name, value);
            if (isId)
            {
                ParentDocument?.Registry.UpdateId(this, oldId, value);
            }
        }

        public string? GetAttribute(string name)
        {
            EnsureValid();
            return RmlUiNative.PtrToString(RmlUiNative.RmlUi_Element_GetAttribute(Handle, name));
        }

        public bool HasAttribute(string name)
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_HasAttribute(Handle, name);
        }

        public void RemoveAttribute(string name)
        {
            EnsureValid();
            bool isId = string.Equals(name, "id", StringComparison.OrdinalIgnoreCase);
            string? oldId = isId ? Id : null;
            RmlUiNative.RmlUi_Element_RemoveAttribute(Handle, name);
            if (isId && !string.IsNullOrEmpty(oldId))
            {
                ParentDocument?.Registry.UpdateId(this, oldId, null);
            }
        }

        public int NumAttributes
        {
            get
            {
                EnsureValid();
                return RmlUiNative.RmlUi_Element_GetNumAttributes(Handle);
            }
        }

        public bool GetAttributeAtIndex(int index, out string? name, out string? value)
        {
            EnsureValid();
            if (RmlUiNative.RmlUi_Element_GetAttributeAtIndex(Handle, index, out IntPtr namePtr, out IntPtr valPtr))
            {
                name = RmlUiNative.PtrToString(namePtr);
                value = RmlUiNative.PtrToString(valPtr);
                return true;
            }
            name = null;
            value = null;
            return false;
        }

        [ThreadStatic]
        private static Dictionary<string, string>? t_enumAttrResults;

        private static readonly RmlUiNative.AttributeEnumCallback s_attributeEnumCallback = (namePtr, valPtr, _) =>
        {
            try
            {
                if (t_enumAttrResults != null && namePtr != IntPtr.Zero)
                {
                    string? name = RmlUiNative.PtrToString(namePtr);
                    string? value = RmlUiNative.PtrToString(valPtr);
                    if (!string.IsNullOrEmpty(name))
                    {
                        t_enumAttrResults[name] = value ?? string.Empty;
                    }
                }
            }
            catch (Exception ex)
            {
                RmlLog.Message(RmlLogType.Error, $"Exception in AttributeEnum callback: {ex.Message}");
            }
        };

        public Dictionary<string, string> GetAttributes()
        {
            EnsureValid();
            var dict = new Dictionary<string, string>(NumAttributes);
            t_enumAttrResults = dict;
            try
            {
                RmlUiNative.RmlUi_Element_GetAttributes(Handle, s_attributeEnumCallback, IntPtr.Zero);
            }
            finally
            {
                t_enumAttrResults = null;
            }
            return dict;
        }


        // ── CSS Properties ───────────────────────────────────────────────

        public void SetProperty(string name, string value)
        {
            EnsureValid();
            RmlUiNative.RmlUi_Element_SetProperty(Handle, name, value);
        }

        public string? GetProperty(string name)
        {
            EnsureValid();
            return RmlUiNative.PtrToString(RmlUiNative.RmlUi_Element_GetProperty(Handle, name));
        }

        public void RemoveProperty(string name)
        {
            EnsureValid();
            RmlUiNative.RmlUi_Element_RemoveProperty(Handle, name);
        }

        // ── Inner RML ────────────────────────────────────────────────────

        public string? InnerRML
        {
            get { EnsureValid(); return RmlUiNative.PtrToString(RmlUiNative.RmlUi_Element_GetInnerRML(Handle)); }
            set
            {
                EnsureValid();
                RmlUiNative.RmlUi_Element_SetInnerRML(Handle, value ?? string.Empty);
            }
        }

        // ── Focus / Click / Visibility ───────────────────────────────────

        public bool Focus()
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_Focus(Handle);
        }

        public void Blur()
        {
            EnsureValid();
            RmlUiNative.RmlUi_Element_Blur(Handle);
        }

        public void Click()
        {
            EnsureValid();
            RmlUiNative.RmlUi_Element_Click(Handle);
        }

        public bool IsVisible(bool includeAncestors = true)
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_IsVisible(Handle, includeAncestors);
        }

        // ── DOM Traversal ────────────────────────────────────────────────

        public RmlElement? Parent
        {
            get { EnsureValid(); return ParentContext.ResolveElement(RmlUiNative.RmlUi_Element_GetParentNode(Handle)); }
        }

        public RmlElement? FirstChild
        {
            get { EnsureValid(); return ParentContext.ResolveElement(RmlUiNative.RmlUi_Element_GetFirstChild(Handle)); }
        }

        public RmlElement? LastChild
        {
            get { EnsureValid(); return ParentContext.ResolveElement(RmlUiNative.RmlUi_Element_GetLastChild(Handle)); }
        }

        public RmlElement? NextSibling
        {
            get { EnsureValid(); return ParentContext.ResolveElement(RmlUiNative.RmlUi_Element_GetNextSibling(Handle)); }
        }

        public RmlElement? PreviousSibling
        {
            get { EnsureValid(); return ParentContext.ResolveElement(RmlUiNative.RmlUi_Element_GetPreviousSibling(Handle)); }
        }

        public int NumChildren(bool includeNonDom = false)
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_GetNumChildren(Handle, includeNonDom);
        }

        public bool HasChildNodes()
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_HasChildNodes(Handle);
        }

        public List<RmlElement> Children
        {
            get
            {
                EnsureValid();
                int count = RmlUiNative.RmlUi_Element_GetNumChildren(Handle, includeNonDom: false);
                var result = new List<RmlElement>(count);
                for (int i = 0; i < count; i++)
                {
                    var child = ParentContext.ResolveElement(RmlUiNative.RmlUi_Element_GetChild(Handle, i));
                    if (child != null) result.Add(child);
                }
                return result;
            }
        }

        // ── DOM Queries ──────────────────────────────────────────────────

        public RmlElement? QuerySelector(string selector)
        {
            EnsureValid();
            return ParentContext.ResolveElement(RmlUiNative.RmlUi_Element_QuerySelector(Handle, selector));
        }

        [ThreadStatic]
        private static RmlContext? t_currentElementContext;
        [ThreadStatic]
        private static List<RmlElement>? t_enumElementResults;

        private static readonly RmlUiNative.ElementEnumCallback s_elementEnumCallback = (elPtr, _) =>
        {
            try
            {
                if (t_enumElementResults != null && t_currentElementContext != null && elPtr != IntPtr.Zero)
                {
                    var el = t_currentElementContext.ResolveElement(elPtr);
                    if (el != null) t_enumElementResults.Add(el);
                }
            }
            catch (Exception ex)
            {
                RmlLog.Message(RmlLogType.Error, $"Exception in Element enumeration callback: {ex.Message}");
            }
        };

        public List<RmlElement> QuerySelectorAll(string selector)
        {
            EnsureValid();
            var results = new List<RmlElement>();
            t_enumElementResults = results;
            t_currentElementContext = ParentContext;
            try
            {
                RmlUiNative.RmlUi_Element_QuerySelectorAll(Handle, selector, s_elementEnumCallback, IntPtr.Zero);
            }
            finally
            {
                t_currentElementContext = null;
                t_enumElementResults = null;
            }
            return results;
        }

        public List<RmlElement> GetElementsByTagName(string tag)
        {
            EnsureValid();
            var results = new List<RmlElement>();
            t_enumElementResults = results;
            t_currentElementContext = ParentContext;
            try
            {
                RmlUiNative.RmlUi_Element_GetElementsByTagName(Handle, tag, s_elementEnumCallback, IntPtr.Zero);
            }
            finally
            {
                t_currentElementContext = null;
                t_enumElementResults = null;
            }
            return results;
        }

        public List<RmlElement> GetElementsByClassName(string className)
        {
            EnsureValid();
            var results = new List<RmlElement>();
            t_enumElementResults = results;
            t_currentElementContext = ParentContext;
            try
            {
                RmlUiNative.RmlUi_Element_GetElementsByClassName(Handle, className, s_elementEnumCallback, IntPtr.Zero);
            }
            finally
            {
                t_currentElementContext = null;
                t_enumElementResults = null;
            }
            return results;
        }

        public bool Matches(string selector)
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_Matches(Handle, selector);
        }

        public bool Contains(RmlElement other)
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_Contains(Handle, other.Handle);
        }

        public RmlElement? GetElementById(string id)
        {
            EnsureValid();
            return ParentContext.ResolveElement(RmlUiNative.RmlUi_Element_GetElementById(Handle, id));
        }

        public RmlElement? Closest(string selectors)
        {
            EnsureValid();
            return ParentContext.ResolveElement(RmlUiNative.RmlUi_Element_Closest(Handle, selectors));
        }

        // ── DOM Mutation ─────────────────────────────────────────────────

        public RmlElement? AppendChild(RmlElement child)
        {
            EnsureValid();
            RequireDocument();
            var result = ParentContext.ResolveElement(RmlUiNative.RmlUi_Element_AppendChild(Handle, child.Handle));
            if (child.Id != null) ParentDocument?.Registry.Register(child);
            return result;
        }

        public RmlElement? InsertBefore(RmlElement child, RmlElement adjacent)
        {
            EnsureValid();
            RequireDocument();
            if (child == null || !child.IsValid || adjacent == null || !adjacent.IsValid) return null;
            var result = ParentContext.ResolveElement(RmlUiNative.RmlUi_Element_InsertBefore(Handle, child.Handle, adjacent.Handle));
            if (child.Id != null) ParentDocument?.Registry.Register(child);
            return result;
        }

        public RmlElement? ReplaceChild(RmlElement insertedChild, RmlElement replacedChild)
        {
            EnsureValid();
            RequireDocument();
            if (insertedChild == null || !insertedChild.IsValid || replacedChild == null || !replacedChild.IsValid) return null;
            return ParentContext.ResolveElement(RmlUiNative.RmlUi_Element_ReplaceChild(Handle, insertedChild.Handle, replacedChild.Handle));
        }

        public bool RemoveChild(RmlElement child)
        {
            EnsureValid();
            RequireDocument();
            return child != null && child.IsValid && RmlUiNative.RmlUi_Element_RemoveChild(Handle, child.Handle);
        }

        // ── Layout ───────────────────────────────────────────────────────

        public float OffsetLeft => Get(RmlUiNative.RmlUi_Element_GetOffsetLeft);
        public float OffsetTop => Get(RmlUiNative.RmlUi_Element_GetOffsetTop);
        public float OffsetWidth => Get(RmlUiNative.RmlUi_Element_GetOffsetWidth);
        public float OffsetHeight => Get(RmlUiNative.RmlUi_Element_GetOffsetHeight);
        public float AbsoluteLeft => Get(RmlUiNative.RmlUi_Element_GetAbsoluteLeft);
        public float AbsoluteTop => Get(RmlUiNative.RmlUi_Element_GetAbsoluteTop);
        public float ClientLeft => Get(RmlUiNative.RmlUi_Element_GetClientLeft);
        public float ClientTop => Get(RmlUiNative.RmlUi_Element_GetClientTop);
        public float ClientWidth => Get(RmlUiNative.RmlUi_Element_GetClientWidth);
        public float ClientHeight => Get(RmlUiNative.RmlUi_Element_GetClientHeight);
        public float Baseline => Get(RmlUiNative.RmlUi_Element_GetBaseline);
        public IntPtr StyleSheet => RmlUiNative.RmlUi_Element_GetStyleSheet(ValidatedHandle);
        public System.Numerics.Vector2 RelativeOffset { get { RmlUiNative.RmlUi_Element_GetRelativeOffset(ValidatedHandle, out float x, out float y); return new System.Numerics.Vector2(x, y); } }
        public System.Numerics.Vector2 AbsoluteOffset { get { RmlUiNative.RmlUi_Element_GetAbsoluteOffset(ValidatedHandle, out float x, out float y); return new System.Numerics.Vector2(x, y); } }
        public int ClipArea { get => RmlUiNative.RmlUi_Element_GetClipArea(ValidatedHandle); set => RmlUiNative.RmlUi_Element_SetClipArea(ValidatedHandle, value); }
        public RmlElement? FocusLeafNode { get { var ptr = RmlUiNative.RmlUi_Element_GetFocusLeafNode(ValidatedHandle); return ptr != IntPtr.Zero ? ParentContext.ResolveElement(ptr) : null; } }
        public float LineHeight => Get(RmlUiNative.RmlUi_Element_GetLineHeight);
        public float ZIndex => Get(RmlUiNative.RmlUi_Element_GetZIndex);

        public void SetOffset(float x, float y, RmlElement? offsetParent = null, bool offsetFixed = false)
        {
            EnsureValid();
            IntPtr parentHandle = (offsetParent != null && offsetParent.IsValid) ? offsetParent.Handle : IntPtr.Zero;
            RmlUiNative.RmlUi_Element_SetOffset(ValidatedHandle, x, y, parentHandle, offsetFixed);
        }

        private float Get(Func<IntPtr, float> nativeCall)
        {
            EnsureValid();
            return nativeCall(Handle);
        }

        // ── Scroll ───────────────────────────────────────────────────────

        public float ScrollLeft
        {
            get { EnsureValid(); return RmlUiNative.RmlUi_Element_GetScrollLeft(ValidatedHandle); }
            set { EnsureValid(); RmlUiNative.RmlUi_Element_SetScrollLeft(ValidatedHandle, value); }
        }

        public float ScrollTop
        {
            get { EnsureValid(); return RmlUiNative.RmlUi_Element_GetScrollTop(ValidatedHandle); }
            set { EnsureValid(); RmlUiNative.RmlUi_Element_SetScrollTop(ValidatedHandle, value); }
        }

        public float ScrollWidth => Get(RmlUiNative.RmlUi_Element_GetScrollWidth);
        public float ScrollHeight => Get(RmlUiNative.RmlUi_Element_GetScrollHeight);

        public void ScrollIntoView(bool alignWithTop = true)
        {
            EnsureValid();
            RmlUiNative.RmlUi_Element_ScrollIntoView(ValidatedHandle, alignWithTop);
        }

        public void ScrollTo(float x, float y, int behavior = 0)
        {
            EnsureValid();
            RmlUiNative.RmlUi_Element_ScrollTo(ValidatedHandle, x, y, behavior);
        }

        // ── Events ───────────────────────────────────────────────────────

        private EventHandler<RmlUiEventArgs>? _clickEvent;
        public event EventHandler<RmlUiEventArgs>? Click_Event
        {
            add
            {
                if (value == null) return;
                bool wasEmpty = _clickEvent == null;
                _clickEvent += value;
                if (wasEmpty) AddNativeListener("click", false);
            }
            remove
            {
                if (value == null) return;
                _clickEvent -= value;
                if (_clickEvent == null) RemoveEventListener("click");
            }
        }

        private EventHandler<RmlUiEventArgs>? _mouseEnter;
        public event EventHandler<RmlUiEventArgs>? MouseEnter
        {
            add
            {
                if (value == null) return;
                bool wasEmpty = _mouseEnter == null;
                _mouseEnter += value;
                if (wasEmpty) AddNativeListener("mouseover", false);
            }
            remove
            {
                if (value == null) return;
                _mouseEnter -= value;
                if (_mouseEnter == null) RemoveEventListener("mouseover");
            }
        }

        private EventHandler<RmlUiEventArgs>? _mouseLeave;
        public event EventHandler<RmlUiEventArgs>? MouseLeave
        {
            add
            {
                if (value == null) return;
                bool wasEmpty = _mouseLeave == null;
                _mouseLeave += value;
                if (wasEmpty) AddNativeListener("mouseout", false);
            }
            remove
            {
                if (value == null) return;
                _mouseLeave -= value;
                if (_mouseLeave == null) RemoveEventListener("mouseout");
            }
        }

        private EventHandler<RmlUiEventArgs>? _keyDown;
        public event EventHandler<RmlUiEventArgs>? KeyDown
        {
            add
            {
                if (value == null) return;
                bool wasEmpty = _keyDown == null;
                _keyDown += value;
                if (wasEmpty) AddNativeListener("keydown", false);
            }
            remove
            {
                if (value == null) return;
                _keyDown -= value;
                if (_keyDown == null) RemoveEventListener("keydown");
            }
        }

        private EventHandler<RmlUiEventArgs>? _customEvent;
        public event EventHandler<RmlUiEventArgs>? CustomEvent
        {
            add => _customEvent += value;
            remove => _customEvent -= value;
        }

        private readonly HashSet<string> _listenedEvents = new();
        private readonly HashSet<string> _listenedEventsCapture = new();

        private readonly Dictionary<Action<RmlUiEventArgs>, List<EventHandler<RmlUiEventArgs>>> _onClickHandlers = new();

        public event Action<RmlUiEventArgs>? OnClick
        {
            add
            {
                if (value == null) return;
                EventHandler<RmlUiEventArgs> handler = (_, e) => value(e);
                if (!_onClickHandlers.TryGetValue(value, out var list))
                {
                    list = new List<EventHandler<RmlUiEventArgs>>();
                    _onClickHandlers[value] = list;
                }
                list.Add(handler);
                Click_Event += handler;
            }
            remove
            {
                if (value == null) return;
                if (_onClickHandlers.TryGetValue(value, out var list) && list.Count > 0)
                {
                    var handler = list[list.Count - 1];
                    list.RemoveAt(list.Count - 1);
                    if (list.Count == 0) _onClickHandlers.Remove(value);
                    Click_Event -= handler;
                }
            }
        }

        public bool DispatchEvent(string eventType)
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_DispatchEvent(ValidatedHandle, eventType);
        }

        public void AddEventListener(string eventType)
        {
            AddNativeListener(eventType, false);
        }

        public void AddEventListenerCapture(string eventType)
        {
            AddNativeListener(eventType, true);
        }

        public void RemoveEventListener(string eventType)
        {
            EnsureValid();
            if (_listenedEvents.Remove(eventType))
            {
                RmlUiNative.RmlUi_Element_RemoveEventListener(ValidatedHandle, eventType, RmlEventDispatcher.GlobalListener, false);
            }
        }

        public void RemoveEventListenerCapture(string eventType)
        {
            EnsureValid();
            if (_listenedEventsCapture.Remove(eventType))
            {
                RmlUiNative.RmlUi_Element_RemoveEventListener(ValidatedHandle, eventType, RmlEventDispatcher.GlobalListener, true);
            }
        }

        private void AddNativeListener(string eventType, bool capture = false)
        {
            EnsureValid();
            var set = capture ? _listenedEventsCapture : _listenedEvents;
            if (set.Add(eventType))
            {
                if (capture)
                {
                    RmlUiNative.RmlUi_Element_AddEventListenerCapture(ValidatedHandle, eventType, RmlEventDispatcher.GlobalListener);
                }
                else
                {
                    RmlUiNative.RmlUi_Element_AddEventListener(ValidatedHandle, eventType, RmlEventDispatcher.GlobalListener);
                }
            }
            ParentDocument?.Registry.Register(this);
        }


        internal void RaiseEvent(string eventType, string targetId, RmlEvent? rmlEvent = null)
        {
            var args = new RmlUiEventArgs(eventType, targetId, rmlEvent);
            switch (eventType)
            {
                case "click": _clickEvent?.Invoke(this, args); break;
                case "mouseover": _mouseEnter?.Invoke(this, args); break;
                case "mouseout": _mouseLeave?.Invoke(this, args); break;
                case "keydown": _keyDown?.Invoke(this, args); break;
                default: _customEvent?.Invoke(this, args); break;
            }
        }

        public RmlDocument? GetOwnerDocument()
        {
            EnsureValid();
            IntPtr docHandle = RmlUiNative.RmlUi_Element_GetOwnerDocument(ValidatedHandle);
            return ParentContext.FindDocument(docHandle);
        }

        public void SetScrollableOverflowRectangle(float x, float y, bool clampScrollOffset = false)
        {
            EnsureValid();
            RmlUiNative.RmlUi_Element_SetScrollableOverflowRectangle(ValidatedHandle, x, y, clampScrollOffset);
        }

        public int NumBoxes
        {
            get
            {
                EnsureValid();
                return RmlUiNative.RmlUi_Element_GetNumBoxes(ValidatedHandle);
            }
        }

        public virtual bool GetIntrinsicDimensions(out float width, out float height, out float ratio)
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_GetIntrinsicDimensions(ValidatedHandle, out width, out height, out ratio);
        }

        public bool IsReplaced
        {
            get
            {
                EnsureValid();
                return RmlUiNative.RmlUi_Element_IsReplaced(ValidatedHandle);
            }
        }

        public bool IsPointWithinElement(float x, float y)
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_IsPointWithinElement(ValidatedHandle, x, y);
        }

        public ulong FontFaceHandle
        {
            get
            {
                EnsureValid();
                return RmlUiNative.RmlUi_Element_GetFontFaceHandle(ValidatedHandle);
            }
        }

        public (float Width, float Height) GetContainingBlock()
        {
            EnsureValid();
            RmlUiNative.RmlUi_Element_GetContainingBlock(ValidatedHandle, out float w, out float h);
            return (w, h);
        }

        public int Position
        {
            get
            {
                EnsureValid();
                return RmlUiNative.RmlUi_Element_GetPosition(ValidatedHandle);
            }
        }

        public int Float
        {
            get
            {
                EnsureValid();
                return RmlUiNative.RmlUi_Element_GetFloat(ValidatedHandle);
            }
        }

        public int Display
        {
            get
            {
                EnsureValid();
                return RmlUiNative.RmlUi_Element_GetDisplay(ValidatedHandle);
            }
        }

        public bool Project(ref float x, ref float y)
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_Project(ValidatedHandle, ref x, ref y);
        }

        public bool ArePseudoClassesSet(string pseudoClasses)
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_ArePseudoClassesSet(ValidatedHandle, pseudoClasses);
        }

        public IntPtr ContextHandle
        {
            get
            {
                EnsureValid();
                return RmlUiNative.RmlUi_Element_GetContext(ValidatedHandle);
            }
        }

        public IntPtr RenderManagerHandle
        {
            get
            {
                EnsureValid();
                return RmlUiNative.RmlUi_Element_GetRenderManager(ValidatedHandle);
            }
        }

        public RmlElement? GetOffsetParent()
        {
            EnsureValid();
            IntPtr ptr = RmlUiNative.RmlUi_Element_GetOffsetParent(ValidatedHandle);
            return ptr != IntPtr.Zero ? ParentContext.ResolveElement(ptr) : null;
        }

        public string? GetEventDispatcherSummary()
        {
            EnsureValid();
            return RmlUiNative.PtrToString(RmlUiNative.RmlUi_Element_GetEventDispatcherSummary(ValidatedHandle));
        }

        public RmlElement? GetClosestScrollableContainer(float scrollX = 1f, float scrollY = 1f)
        {
            EnsureValid();
            IntPtr ptr = RmlUiNative.RmlUi_Element_GetClosestScrollableContainer(ValidatedHandle, scrollX, scrollY);
            return ptr != IntPtr.Zero ? ParentContext.ResolveElement(ptr) : null;
        }

        public IntPtr DataModelHandle
        {
            get
            {
                EnsureValid();
                return RmlUiNative.RmlUi_Element_GetDataModel(ValidatedHandle);
            }
        }

        public virtual void ProcessDefaultAction(RmlEvent rmlEvent)
        {
            EnsureValid();
            if (rmlEvent != null)
            {
                RmlUiNative.RmlUi_Element_ProcessDefaultAction(ValidatedHandle, rmlEvent.Handle);
            }
        }

        public void SetBox(IntPtr box) => RmlUiNative.RmlUi_Element_SetBox(ValidatedHandle, box);
        public void AddBox(IntPtr box, float offsetX, float offsetY) => RmlUiNative.RmlUi_Element_AddBox(ValidatedHandle, box, offsetX, offsetY);
        public IntPtr GetBox() => RmlUiNative.RmlUi_Element_GetBox(ValidatedHandle);
        public IntPtr GetBox(int index, out float offsetX, out float offsetY) => RmlUiNative.RmlUi_Element_GetBoxByIndex(ValidatedHandle, index, out offsetX, out offsetY);
        public RmlRenderBox? GetRenderBox(int fillArea, int index)
        {
            EnsureValid();
            IntPtr ptr = RmlUiNative.RmlUi_Element_GetRenderBox(ValidatedHandle, fillArea, index);
            return ptr != IntPtr.Zero ? new RmlRenderBox(ptr) : null;
        }
        public IntPtr GetLocalProperty(string name) => RmlUiNative.RmlUi_Element_GetLocalProperty(ValidatedHandle, name);
        public IntPtr GetLocalProperty(int id) => RmlUiNative.RmlUi_Element_GetLocalPropertyById(ValidatedHandle, id);
        public IntPtr GetLocalStyleProperties() => RmlUiNative.RmlUi_Element_GetLocalStyleProperties(ValidatedHandle);
        public float ResolveLength(float value, int unit) => RmlUiNative.RmlUi_Element_ResolveLength(ValidatedHandle, value, unit);
        public float ResolveNumericValue(float value, int unit, float baseValue) => RmlUiNative.RmlUi_Element_ResolveNumericValue(ValidatedHandle, value, unit, baseValue);
        public RmlPropertiesIteratorView? IterateLocalProperties(RmlElement? filterInheritedBy = null)
        {
            EnsureValid();
            IntPtr ptr = RmlUiNative.RmlUi_Element_IterateLocalProperties(ValidatedHandle, filterInheritedBy?.Handle ?? IntPtr.Zero);
            return ptr != IntPtr.Zero ? new RmlPropertiesIteratorView(ptr) : null;
        }
        public void SetAttributes(IntPtr attributes) => RmlUiNative.RmlUi_Element_SetAttributes(ValidatedHandle, attributes);
        public IntPtr GetStyle() => RmlUiNative.RmlUi_Element_GetStyle(ValidatedHandle);
        public IntPtr GetEventDispatcher() => RmlUiNative.RmlUi_Element_GetEventDispatcher(ValidatedHandle);
        public IntPtr GetElementBackgroundBorder() => RmlUiNative.RmlUi_Element_GetElementBackgroundBorder(ValidatedHandle);
        public IntPtr GetElementScroll() => RmlUiNative.RmlUi_Element_GetElementScroll(ValidatedHandle);
        public IntPtr GetTransformState() => RmlUiNative.RmlUi_Element_GetTransformState(ValidatedHandle);
        public void SetInstancer(IntPtr instancer) => RmlUiNative.RmlUi_Element_SetInstancer(ValidatedHandle, instancer);
        public IntPtr GetComputedValues() => RmlUiNative.RmlUi_Element_GetComputedValues(ValidatedHandle);

        public static void FreeRenderBox(IntPtr renderBox) => RmlUiNative.RmlUi_RenderBox_Free(renderBox);
        public static void FreePropertiesIteratorView(IntPtr iteratorView) => RmlUiNative.RmlUi_PropertiesIteratorView_Free(iteratorView);
    }

    public sealed partial class RmlRenderBox : IDisposable
    {
        public IntPtr Handle { get; private set; }

        public RmlRenderBox(IntPtr handle)
        {
            Handle = handle;
        }

        ~RmlRenderBox()
        {
            Dispose(false);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private void Dispose(bool disposing)
        {
            if (Handle != IntPtr.Zero)
            {
                RmlUiNative.RmlUi_RenderBox_Free(Handle);
                Handle = IntPtr.Zero;
            }
        }
    }

    public sealed class RmlPropertiesIteratorView : IDisposable
    {
        public IntPtr Handle { get; private set; }

        public RmlPropertiesIteratorView(IntPtr handle)
        {
            Handle = handle;
        }

        ~RmlPropertiesIteratorView()
        {
            Dispose(false);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private void Dispose(bool disposing)
        {
            if (Handle != IntPtr.Zero)
            {
                RmlUiNative.RmlUi_PropertiesIteratorView_Free(Handle);
                Handle = IntPtr.Zero;
            }
        }
    }
}
