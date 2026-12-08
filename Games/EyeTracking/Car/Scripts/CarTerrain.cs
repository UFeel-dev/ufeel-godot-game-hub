using System;
using System.Collections.Generic;
using Godot;

namespace GameHub.Car
{
    public partial class CarTerrain : StaticBody3D
    {
        private const int ChunkCells = 64;
        private const int PatchSamples = 32;

        [Export] private CollisionShape3D heightField = null!;
        [Export] private Material material = null!;
        [Export] private Godot.Collections.Array<TerrainDetail> details = new();
        [Export] private float detailDistance = 80f;

        private float[] heights = Array.Empty<float>();
        private int width;
        private int depth;
        private Transform3D gridToLocal;

        public override void _Ready()
        {
            HeightMapShape3D shape = (HeightMapShape3D)heightField.Shape;
            heights = shape.MapData;
            width = shape.MapWidth;
            depth = shape.MapDepth;
            gridToLocal = heightField.Transform.TranslatedLocal(new Vector3(-(width - 1) / 2f, 0f, -(depth - 1) / 2f));

            for (int z = 0; z < depth - 1; z += ChunkCells)
            {
                for (int x = 0; x < width - 1; x += ChunkCells)
                    AddChunk(x, z, Math.Min(ChunkCells, width - 1 - x), Math.Min(ChunkCells, depth - 1 - z));
            }

            foreach (TerrainDetail detail in details)
                Scatter(detail);
        }

        public float HeightAt(Vector3 globalPosition)
        {
            Vector3 grid = gridToLocal.AffineInverse() * ToLocal(globalPosition);
            float x = Math.Clamp(grid.X, 0f, width - 1);
            float z = Math.Clamp(grid.Z, 0f, depth - 1);
            return ToGlobal(gridToLocal * new Vector3(x, HeightAt(x, z), z)).Y;
        }

        private Vector3 GridPoint(int x, int z)
        {
            x = Math.Clamp(x, 0, width - 1);
            z = Math.Clamp(z, 0, depth - 1);
            return gridToLocal * new Vector3(x, heights[(z * width) + x], z);
        }

        private float HeightAt(float gridX, float gridZ)
        {
            int x = Math.Clamp((int)gridX, 0, width - 2);
            int z = Math.Clamp((int)gridZ, 0, depth - 2);
            float tx = gridX - x;
            float tz = gridZ - z;
            int row = z * width;
            float near = Mathf.Lerp(heights[row + x], heights[row + x + 1], tx);
            float far = Mathf.Lerp(heights[row + width + x], heights[row + width + x + 1], tx);
            return Mathf.Lerp(near, far, tz);
        }

        private void AddChunk(int startX, int startZ, int cellsX, int cellsZ)
        {
            int columns = cellsX + 1;
            int count = columns * (cellsZ + 1);
            Vector3[] vertices = new Vector3[count];
            Vector3[] normals = new Vector3[count];
            float[] tangents = new float[count * 4];
            Vector2[] uvs = new Vector2[count];
            int[] indices = new int[cellsX * cellsZ * 6];

            for (int z = 0; z <= cellsZ; z++)
            {
                for (int x = 0; x <= cellsX; x++)
                {
                    int gridX = startX + x;
                    int gridZ = startZ + z;
                    int i = (z * columns) + x;
                    vertices[i] = GridPoint(gridX, gridZ);
                    Vector3 alongX = GridPoint(gridX + 1, gridZ) - GridPoint(gridX - 1, gridZ);
                    Vector3 alongZ = GridPoint(gridX, gridZ + 1) - GridPoint(gridX, gridZ - 1);
                    Vector3 normal = alongZ.Cross(alongX).Normalized();
                    Vector3 tangent = (alongX - (normal * normal.Dot(alongX))).Normalized();
                    normals[i] = normal;
                    tangents[i * 4] = tangent.X;
                    tangents[(i * 4) + 1] = tangent.Y;
                    tangents[(i * 4) + 2] = tangent.Z;
                    tangents[(i * 4) + 3] = 1f;
                    uvs[i] = new Vector2((float)gridX / (width - 1), (float)gridZ / (depth - 1));
                }
            }

            int index = 0;
            for (int z = 0; z < cellsZ; z++)
            {
                for (int x = 0; x < cellsX; x++)
                {
                    int corner = (z * columns) + x;
                    indices[index++] = corner;
                    indices[index++] = corner + 1;
                    indices[index++] = corner + columns;
                    indices[index++] = corner + 1;
                    indices[index++] = corner + columns + 1;
                    indices[index++] = corner + columns;
                }
            }

            Godot.Collections.Array arrays = new();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = vertices;
            arrays[(int)Mesh.ArrayType.Normal] = normals;
            arrays[(int)Mesh.ArrayType.Tangent] = tangents;
            arrays[(int)Mesh.ArrayType.TexUV] = uvs;
            arrays[(int)Mesh.ArrayType.Index] = indices;

            ArrayMesh mesh = new();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            mesh.SurfaceSetMaterial(0, material);
            AddChild(new MeshInstance3D
            {
                Name = $"Chunk_{startX / ChunkCells}_{startZ / ChunkCells}",
                Mesh = mesh,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided,
            });
        }

        private void Scatter(TerrainDetail detail)
        {
            if (detail.Coverage == null || detail.Mesh == null)
                return;

            Image coverage = detail.Coverage;
            int resolution = coverage.GetWidth();
            byte[] samples = coverage.GetData();
            float gridPerSample = (float)(width - 1) / resolution;
            Vector3 cell = gridToLocal.Basis * new Vector3(gridPerSample, 0f, gridPerSample);
            float footprint = Mathf.Pow((detail.WidthRange.X + detail.WidthRange.Y) / 2f, 2f);
            float perSample = detail.TargetCoverage * cell.X * cell.Z / footprint / byte.MaxValue;
            float patchSize = PatchSamples * cell.X;
            float range = detailDistance + (patchSize * Mathf.Sqrt2 / 2f);

            Random random = new(detail.NoiseSeed);
            FastNoiseLite noise = new() { NoiseType = FastNoiseLite.NoiseTypeEnum.Perlin, Seed = detail.NoiseSeed, Frequency = detail.NoiseSpread, FractalType = FastNoiseLite.FractalTypeEnum.None };
            List<Transform3D> transforms = new();
            List<Color> colors = new();

            for (int patchZ = 0; patchZ < resolution; patchZ += PatchSamples)
            {
                for (int patchX = 0; patchX < resolution; patchX += PatchSamples)
                {
                    transforms.Clear();
                    colors.Clear();
                    Vector3 center = gridToLocal * new Vector3((patchX + (PatchSamples / 2f)) * gridPerSample, 0f, (patchZ + (PatchSamples / 2f)) * gridPerSample);
                    for (int z = patchZ; z < patchZ + PatchSamples; z++)
                    {
                        for (int x = patchX; x < patchX + PatchSamples; x++)
                        {
                            float expected = samples[(z * resolution) + x] * perSample;
                            int amount = (int)expected + (random.NextDouble() < expected % 1f ? 1 : 0);
                            for (int i = 0; i < amount; i++)
                                AddInstance(detail, noise, random, (x + (float)random.NextDouble()) * gridPerSample, (z + (float)random.NextDouble()) * gridPerSample, center, transforms, colors);
                        }
                    }

                    if (transforms.Count > 0)
                        AddPatch(detail, center, range, transforms, colors);
                }
            }
        }

        private void AddInstance(TerrainDetail detail, FastNoiseLite noise, Random random, float gridX, float gridZ, Vector3 center, List<Transform3D> transforms, List<Color> colors)
        {
            Vector3 position = gridToLocal * new Vector3(gridX, HeightAt(gridX, gridZ), gridZ);
            float amount = Mathf.Clamp((noise.GetNoise2D(position.X, position.Z) + 1f) / 2f, 0f, 1f);
            float scaleX = Mathf.Lerp(detail.WidthRange.X, detail.WidthRange.Y, amount);
            float scaleY = Mathf.Lerp(detail.HeightRange.X, detail.HeightRange.Y, amount);
            float yaw = detail.RandomRotation ? (float)random.NextDouble() * Mathf.Tau : 0f;
            Basis basis = new Basis(Vector3.Up, yaw).Scaled(new Vector3(scaleX, scaleY, scaleX));
            transforms.Add(new Transform3D(basis, position - center));
            colors.Add(detail.HealthyColor.Lerp(detail.DryColor, amount));
        }

        private void AddPatch(TerrainDetail detail, Vector3 center, float range, List<Transform3D> transforms, List<Color> colors)
        {
            MultiMesh multimesh = new()
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseColors = true,
                Mesh = detail.Mesh,
                InstanceCount = transforms.Count,
            };
            for (int i = 0; i < transforms.Count; i++)
            {
                multimesh.SetInstanceTransform(i, transforms[i]);
                multimesh.SetInstanceColor(i, colors[i]);
            }

            AddChild(new MultiMeshInstance3D
            {
                Name = "Detail",
                Position = center,
                Multimesh = multimesh,
                MaterialOverride = detail.Material,
                CastShadow = detail.CastShadow,
                VisibilityRangeEnd = range,
            });
        }
    }
}
