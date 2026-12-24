using System.Linq;
using Godot;

namespace GameHub.Common
{
    public static class SolidMeshConversion
    {
        public static ArrayMesh ToGodot(this SolidMesh solid)
        {
            Godot.Collections.Array arrays = new();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = solid.Vertices.Select(point => point.ToGodot()).ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = solid.Normals.Select(normal => normal.ToGodot()).ToArray();
            arrays[(int)Mesh.ArrayType.Index] = solid.Triangles.ToArray();

            ArrayMesh mesh = new();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            return mesh;
        }

        public static void AddSolid(this Node3D parent, SolidMesh solid, Material material)
        {
            parent.AddChild(new MeshInstance3D { Mesh = solid.ToGodot(), MaterialOverride = material });
        }
    }
}
