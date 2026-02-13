using Autodesk.Revit.DB;
using System.Collections.Generic;

namespace FloorToDirectShapeToposolid
{
    // Minimal MeshBuilder to satisfy compilation. It collects vertices and triangle indices.
    // ToMesh currently returns null because Revit's Mesh has no public constructor.
    // This placeholder prevents CS0246 and lets you implement a full builder later.
    public class MeshBuilder
    {
        private readonly List<XYZ> _vertices = new List<XYZ>();
        private readonly List<int> _triangles = new List<int>();

        public void AddVertex(XYZ v)
        {
            _vertices.Add(v);
        }

        public void AddTriangle(int i0, int i1, int i2)
        {
            _triangles.Add(i0);
            _triangles.Add(i1);
            _triangles.Add(i2);
        }

        public Mesh ToMesh()
        {
            // Revit API does not expose a public Mesh constructor.
            // Implement mesh creation using TessellatedShapeBuilder or other API calls if needed.
            return null;
        }
    }
}
