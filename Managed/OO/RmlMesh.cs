using System.Collections.Generic;

namespace RmlUiSharp
{
    /// <summary>A managed mesh whose indices reference its vertex list.</summary>
    public sealed class RmlMesh
    {
        public List<RmlVertex> Vertices { get; } = new();
        public List<int> Indices { get; } = new();
        public bool HasGeometry => Indices.Count != 0;

        internal void Append((RmlVertex[] Vertices, int[] Indices) mesh)
        {
            int offset = Vertices.Count;
            Vertices.EnsureCapacity(checked(offset + mesh.Vertices.Length));
            Indices.EnsureCapacity(checked(Indices.Count + mesh.Indices.Length));
            Vertices.AddRange(mesh.Vertices);
            foreach (int index in mesh.Indices)
                Indices.Add(offset + index);
        }
    }
}
