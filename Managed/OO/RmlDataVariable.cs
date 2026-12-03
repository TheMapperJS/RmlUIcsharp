using System;
using System.Collections.Generic;

namespace RmlUiSharp
{
    public enum RmlDataVariableKind
    {
        Scalar = 0,
        Array = 1,
        Struct = 2
    }

    /// <summary>A custom data-model node. Reuse the same instance when returning the same child.</summary>
    public abstract class RmlDataVariable
    {
        protected RmlDataVariable(RmlDataVariableKind kind)
        {
            if (kind is < RmlDataVariableKind.Scalar or > RmlDataVariableKind.Struct)
                throw new ArgumentOutOfRangeException(nameof(kind));
            Kind = kind;
        }

        public RmlDataVariableKind Kind { get; }
        public virtual bool TryRead(out object? value) { value = null; return false; }
        public virtual bool TryWrite(object? value) => false;
        public virtual int Count => 0;
        public virtual RmlDataVariable? GetChild(int index) => null;
        public virtual RmlDataVariable? GetChild(string name) => null;
        public virtual IEnumerable<string> MemberNames => System.Array.Empty<string>();

        public static RmlDataVariable Scalar(Func<object?> getter, Action<object?>? setter = null)
        {
            ArgumentNullException.ThrowIfNull(getter);
            return new ScalarNode(getter, setter);
        }

        public static RmlDataVariable Array(IReadOnlyList<RmlDataVariable> items)
        {
            ArgumentNullException.ThrowIfNull(items);
            return new ArrayNode(items);
        }

        public static RmlDataVariable Struct(IReadOnlyDictionary<string, RmlDataVariable> members)
        {
            ArgumentNullException.ThrowIfNull(members);
            return new StructNode(members);
        }

        private sealed class ScalarNode(Func<object?> getter, Action<object?>? setter) : RmlDataVariable(RmlDataVariableKind.Scalar)
        {
            public override bool TryRead(out object? value) { value = getter(); return true; }

            public override bool TryWrite(object? value)
            {
                if (setter == null) return false;
                setter(value);
                return true;
            }
        }

        private sealed class ArrayNode(IReadOnlyList<RmlDataVariable> items) : RmlDataVariable(RmlDataVariableKind.Array)
        {
            public override int Count => items.Count;
            public override RmlDataVariable? GetChild(int index) => (uint)index < (uint)items.Count ? items[index] : null;
        }

        private sealed class StructNode(IReadOnlyDictionary<string, RmlDataVariable> members) : RmlDataVariable(RmlDataVariableKind.Struct)
        {
            public override IEnumerable<string> MemberNames => members.Keys;
            public override RmlDataVariable? GetChild(string name) => members.GetValueOrDefault(name);
        }
    }

    public partial class RmlDataModel
    {
        private enum VariableOperation { Read, Write, Count, Child, Members }

        /// <summary>Binds a custom scalar, array, or struct. Resolved nodes are kept until the model is disposed.</summary>
        public unsafe bool BindVariable(string name, RmlDataVariable root)
        {
            EnsureNotDisposed();
            ArgumentException.ThrowIfNullOrEmpty(name);
            ArgumentNullException.ThrowIfNull(root);
            var nodes = new List<RmlDataVariable> { root };
            var ids = new Dictionary<RmlDataVariable, int>(ReferenceEqualityComparer.Instance) { [root] = 1 };

            RmlUiNative.VariableCallback callback = (operation, id, member, index, value, childKind) =>
            {
                try
                {
                    var node = nodes[id - 1];
                    switch ((VariableOperation)operation)
                    {
                        case VariableOperation.Read:
                            if (!node.TryRead(out var output)) return 0;
                            RmlVariantValue.WriteResult(value, output);
                            return 1;
                        case VariableOperation.Write:
                            return RmlUiNative.RmlUi_Variant_Read(value, out var input) && node.TryWrite(input.Box()) ? 1 : 0;
                        case VariableOperation.Count:
                            return Math.Max(0, node.Count);
                        case VariableOperation.Child:
                            var child = index >= 0 ? node.GetChild(index) : node.GetChild(RmlUiNative.PtrToString(member) ?? string.Empty);
                            if (child == null) return 0;
                            if (!ids.TryGetValue(child, out int childId))
                            {
                                childId = nodes.Count + 1;
                                nodes.Add(child);
                                ids.Add(child, childId);
                            }
                            *childKind = (int)child.Kind;
                            return childId;
                        case VariableOperation.Members:
                            foreach (string memberName in node.MemberNames)
                                RmlUiNative.RmlUi_Variable_AddMemberName(value, memberName);
                            return 1;
                        default:
                            return 0;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("RmlUi variable binding '{0}' failed: {1}", name, ex);
                    return 0;
                }
            };

            if (!RmlUiNative.RmlUi_DataModel_BindCustomVariable(_modelHandle, name, root.Kind, callback))
                return false;

            _bindingCallbacks.Add(callback);
            return true;
        }
    }
}
