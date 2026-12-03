using System;
using System.Collections.Generic;

namespace RmlUiSharp
{
    internal sealed class ElementRegistry
    {
        private readonly Dictionary<string, RmlElement> _byId = new();
        private readonly Dictionary<IntPtr, RmlElement> _byHandle = new();

        public RmlElement GetOrWrap(RmlDocument document, IntPtr handle)
        {
            if (_byHandle.TryGetValue(handle, out var existing))
                return existing;

            string? tag = RmlUiNative.PtrToString(RmlUiNative.RmlUi_Element_GetTagName(handle));
            RmlElement element = tag switch
            {
                "input" => new RmlElementInput(document, handle),
                "select" => new RmlElementSelect(document, handle),
                "textarea" => new RmlElementTextArea(document, handle),
                "tabset" => new RmlElementTabSet(document, handle),
                "progress" => new RmlElementProgress(document, handle),
                "form" => new RmlElementForm(document, handle),
                "#text" => new RmlElementText(document, handle),
                _ => new RmlElement(document, handle)
            };

            _byHandle[handle] = element;

            var id = RmlUiNative.PtrToString(RmlUiNative.RmlUi_Element_GetId(handle));
            if (!string.IsNullOrEmpty(id))
                _byId[id] = element;

            return element;
        }

        public T GetOrWrapAs<T>(RmlDocument document, IntPtr handle, Func<RmlDocument, IntPtr, T> factory) where T : RmlElement
        {
            if (_byHandle.TryGetValue(handle, out var existing))
            {
                if (existing is T typed)
                    return typed;

                // Upgrade base wrapper to typed wrapper
                var typedElement = factory(document, handle);
                _byHandle[handle] = typedElement;

                var existingId = existing.Id ?? RmlUiNative.PtrToString(RmlUiNative.RmlUi_Element_GetId(handle));
                if (!string.IsNullOrEmpty(existingId))
                    _byId[existingId!] = typedElement;

                existing.Invalidate();
                return typedElement;
            }

            var element = factory(document, handle);
            _byHandle[handle] = element;

            var id = RmlUiNative.PtrToString(RmlUiNative.RmlUi_Element_GetId(handle));
            if (!string.IsNullOrEmpty(id))
                _byId[id] = element;

            return element;
        }

        public void Register(RmlElement element)
        {
            if (!string.IsNullOrEmpty(element.Id))
                _byId[element.Id!] = element;
        }

        public void UpdateId(RmlElement element, string? oldId, string? newId)
        {
            if (!string.IsNullOrEmpty(oldId))
                _byId.Remove(oldId!);

            if (!string.IsNullOrEmpty(newId))
                _byId[newId!] = element;
        }

        public bool TryGetById(string id, out RmlElement? element) => _byId.TryGetValue(id, out element);

        public bool TryGetByHandle(IntPtr handle, out RmlElement? element) => _byHandle.TryGetValue(handle, out element);

        public void Unregister(RmlElement element)
        {
            if (element == null) return;
            _byHandle.Remove(element.Handle);
            if (!string.IsNullOrEmpty(element.Id))
                _byId.Remove(element.Id!);
        }

        public void InvalidateHandle(IntPtr handle)
        {
            if (!_byHandle.Remove(handle, out var element)) return;
            string? registeredId = null;
            foreach (var (id, registered) in _byId)
            {
                if (ReferenceEquals(registered, element))
                {
                    registeredId = id;
                    break;
                }
            }
            if (registeredId != null) _byId.Remove(registeredId);
            element.Invalidate();
        }

        public void InvalidateDescendantsOf(IntPtr parentHandle)
        {
            if (parentHandle == IntPtr.Zero || _byHandle.Count <= 1) return;

            List<IntPtr>? toRemove = null;
            foreach (var kvp in _byHandle)
            {
                IntPtr handle = kvp.Key;
                if (handle == parentHandle) continue;

                if (RmlUiNative.RmlUi_Element_Contains(parentHandle, handle))
                {
                    toRemove ??= new List<IntPtr>();
                    toRemove.Add(handle);
                }
            }

            if (toRemove != null)
            {
                foreach (var handle in toRemove)
                {
                    if (_byHandle.Remove(handle, out var element))
                    {
                        if (!string.IsNullOrEmpty(element.Id))
                            _byId.Remove(element.Id!);
                        element.Invalidate();
                    }
                }
            }
        }

        public void InvalidateAll()
        {
            foreach (var element in _byHandle.Values)
                element.Invalidate();
            _byHandle.Clear();
            _byId.Clear();
        }
    }

    internal static class RmlEventDispatcher
    {
        public static readonly RmlUiNative.EventListenerCallback GlobalListener = OnNativeEvent;

        private static void OnNativeEvent(IntPtr eventPtr, string eventType, string elementId, string targetId)
        {
            RmlEvent? rmlEvent = null;
            try
            {
                rmlEvent = eventPtr != IntPtr.Zero ? new RmlEvent(eventPtr) : null;
                IntPtr currentHandle = rmlEvent?.CurrentElementHandle ?? IntPtr.Zero;

                IntPtr contextHandle = currentHandle != IntPtr.Zero ? RmlUiNative.RmlUi_Element_GetContext(currentHandle) : IntPtr.Zero;
                RmlContext? context = null;
                if (contextHandle != IntPtr.Zero)
                    RmlContext.ActiveContexts.TryGetValue(contextHandle, out context);
                else if (currentHandle != IntPtr.Zero)
                {
                    foreach (var candidate in RmlContext.ActiveContexts.Values)
                    {
                        if (!candidate.TracksElement(currentHandle)) continue;
                        context = candidate;
                        break;
                    }
                }
                else
                    context = RmlContext.Current;

                if (context == null) return;

                if (currentHandle != IntPtr.Zero)
                {
                    context.ResolveElement(currentHandle)?.RaiseEvent(eventType, targetId, rmlEvent);
                    return;
                }

                if (currentHandle == IntPtr.Zero && !string.IsNullOrEmpty(elementId))
                {
                    foreach (var document in context.Documents)
                    {
                        if (document.Registry.TryGetById(elementId, out var element) && element != null)
                        {
                            element.RaiseEvent(eventType, targetId, rmlEvent);
                            return;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                RmlLog.Message(RmlLogType.Error, $"Exception in OnNativeEvent ({eventType}): {ex.Message}");
            }
            finally
            {
                rmlEvent?.Invalidate();
            }
        }
    }
}
