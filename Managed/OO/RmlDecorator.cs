using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public abstract class RmlDecorator
    {
        public abstract void Render(RmlElement element);
    }

    public static class RmlDecoratorManager
    {
        private static readonly List<Delegate> _pinnedDelegates = new();

        internal static void ClearRegistrations() => _pinnedDelegates.Clear();

        /// <summary>Registers a decorator factory that receives the argument text inside the RCSS parentheses.</summary>
        public static bool RegisterDecoratorInstancer(string name, Func<string, string, RmlDecorator?> factory)
        {
            RmlUiNative.DecoratorInstanceDelegate instCb = (decoratorName, value) =>
            {
                try
                {
                    var dec = factory(decoratorName, value);
                    if (dec == null) return IntPtr.Zero;
                    GCHandle handle = GCHandle.Alloc(dec);
                    return GCHandle.ToIntPtr(handle);
                }
                catch (Exception ex)
                {
                    RmlLog.Message(RmlLogType.Error, $"Exception in DecoratorInstanceDelegate ({decoratorName}): {ex.Message}");
                    return IntPtr.Zero;
                }
            };

            RmlUiNative.DecoratorReleaseDelegate relCb = (decoratorData) =>
            {
                try
                {
                    if (decoratorData != IntPtr.Zero)
                    {
                        GCHandle handle = GCHandle.FromIntPtr(decoratorData);
                        if (handle.IsAllocated) handle.Free();
                    }
                }
                catch (Exception ex)
                {
                    RmlLog.Message(RmlLogType.Error, $"Exception in DecoratorReleaseDelegate: {ex.Message}");
                }
            };

            RmlUiNative.DecoratorRenderDelegate rndCb = (decoratorData, elementHandle, elementData) =>
            {
                try
                {
                    if (decoratorData == IntPtr.Zero || elementHandle == IntPtr.Zero) return;
                    GCHandle handle = GCHandle.FromIntPtr(decoratorData);
                    if (handle.IsAllocated && handle.Target is RmlDecorator decorator)
                    {
                        IntPtr ownerDocHandle = RmlUiNative.RmlUi_Element_GetOwnerDocument(elementHandle);
                        IntPtr contextHandle = RmlUiNative.RmlUi_Element_GetContext(elementHandle);

                        RmlContext? context = null;
                        if (contextHandle != IntPtr.Zero && RmlContext.ActiveContexts.TryGetValue(contextHandle, out var activeCtx))
                        {
                            context = activeCtx;
                        }
                        else
                        {
                            context = RmlContext.Current;
                        }

                        if (context != null)
                        {
                            RmlElement? element = null;
                            if (ownerDocHandle != IntPtr.Zero)
                            {
                                foreach (var doc in context.Documents)
                                {
                                    if (doc.Handle == ownerDocHandle)
                                    {
                                        element = doc.Wrap(elementHandle);
                                        break;
                                    }
                                }
                            }

                            if (element == null)
                            {
                                foreach (var doc in context.Documents)
                                {
                                    if (doc.Registry.TryGetByHandle(elementHandle, out var existing))
                                    {
                                        element = existing;
                                        break;
                                    }
                                }
                            }

                            if (element != null)
                            {
                                decorator.Render(element);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    RmlLog.Message(RmlLogType.Error, $"Exception in DecoratorRenderDelegate: {ex.Message}");
                }
            };

            if (!RmlUiNative.RmlUi_RegisterDecoratorInstancer(name, instCb, relCb, rndCb))
                return false;

            _pinnedDelegates.Add(instCb);
            _pinnedDelegates.Add(relCb);
            _pinnedDelegates.Add(rndCb);

            return true;
        }
    }
}
