using System.Runtime.InteropServices;
using UnityEngine;

public class MeshGenerator : MonoBehaviour
{
    private static Mesh _mesh;
    private static float[] _heightMap;

    private void Start()
    {
        _heightMap = new float[0];
    }

    public static Mesh GenerateMesh(Settings settings, Vector2 topLeftCorner)
    {
        Settings.Mode mode = settings.meshGenerationMode;
        if (mode == Settings.Mode.CPU) return GenerateMeshCPU(settings, topLeftCorner);
        if (mode == Settings.Mode.GPU) return GetHeightArrayGPU(settings, topLeftCorner);
        else
        {
            Debug.Log("GenerateMesh returns null");
            return null;
        }
    }

    public static Mesh GenerateMeshCPU(Settings settings, Vector2 TopLeftCorner)
    {
        var startTime = Time.realtimeSinceStartup;

        _mesh = new Mesh();

        float numVertsPerLine_f = settings.ChunkSize;
        int numVertsPerLine = settings.ChunkSize;
        int numVerts = (int)System.Math.Pow(numVertsPerLine, 2);

        // Contains texture coordinates between 0 y 1.
        // Accessed through VertexIdx.
        Vector2[] uvs = new Vector2[numVerts];
        // Contains each vertex normal.
        // Accessed through VertexIdx.
        Vector3[] normals = new Vector3[numVerts];
        // Contains vertices positions.
        // Accessed through VertexIdx.
        Vector3[] vertices = new Vector3[numVerts];
        // Contains vertices index forming each triangle.
        // Accessed through its own index.
        int[] triangles = new int[(int)Mathf.Pow(numVertsPerLine - 1, 2) * 6];

        _heightMap = HeightMapGenerator.GenerateHeightMap(settings, TopLeftCorner);

        int trianglesIdx = 0;
        int vertexIdx = 0;

        for (int y = 0; y < numVertsPerLine; y++)
        {
            for (int x = 0; x < numVertsPerLine; x++)
            {
                vertexIdx = x + y * numVertsPerLine;

                vertices[vertexIdx].x = x;
                vertices[vertexIdx].y = _heightMap[vertexIdx];
                vertices[vertexIdx].z = y;

                uvs[vertexIdx].x = x / numVertsPerLine_f;
                uvs[vertexIdx].y = y / numVertsPerLine_f;

                if (x < numVertsPerLine - 1 && y < numVertsPerLine - 1)
                {
                    // First triangle
                    triangles[trianglesIdx] = vertexIdx;
                    triangles[trianglesIdx + 1] = vertexIdx + numVertsPerLine;
                    triangles[trianglesIdx + 2] = vertexIdx + 1 + numVertsPerLine;
                    // Second triangle
                    triangles[trianglesIdx + 3] = vertexIdx + 1;
                    triangles[trianglesIdx + 4] = vertexIdx;
                    triangles[trianglesIdx + 5] = vertexIdx + 1 + numVertsPerLine;

                    trianglesIdx += 6;
                }
            }
        }

        int trianglesCount = triangles.Length / 3;
        int normalTriangleIndex;
        int vertexIndexA;
        int vertexIndexB;
        int vertexIndexC;
        Vector3 pointA;
        Vector3 pointB;
        Vector3 pointC;
        Vector3 sideAB;
        Vector3 sideAC;

        for (int i = 0; i < trianglesCount; i++)
        {
            normalTriangleIndex = i * 3;

            vertexIndexA = triangles[normalTriangleIndex];
            vertexIndexB = triangles[normalTriangleIndex + 1];
            vertexIndexC = triangles[normalTriangleIndex + 2];

            pointA = vertices[vertexIndexA];
            pointB = vertices[vertexIndexB];
            pointC = vertices[vertexIndexC];

            sideAB = pointB - pointA;
            sideAC = pointC - pointA;

            Vector3 triangleNormal = Vector3.Cross(sideAB, sideAC).normalized;

            normals[vertexIndexA] += triangleNormal;
            normals[vertexIndexB] += triangleNormal;
            normals[vertexIndexC] += triangleNormal;
        }

        _mesh.vertices = vertices;
        _mesh.triangles = triangles;
        _mesh.normals = normals;
        _mesh.uv = uvs;

        TerrainGenerator.AddTime(Time.realtimeSinceStartup - startTime, 1);

        return _mesh;
    }

    public static Mesh GetHeightArrayGPU(Settings settings, Vector2 TopLeftCorner)
    {
        var startTime = Time.realtimeSinceStartup;

        _heightMap = HeightMapGenerator.GenerateHeightMap(settings, TopLeftCorner);

        int numVertsPerLineI = settings.ChunkSize;
        float numVertsPerLineF = (float)settings.ChunkSize;
        int numVerts = (int)Mathf.Pow(numVertsPerLineI, 2);
        int numTriangles = (int)Mathf.Pow(numVertsPerLineI - 1, 2) * 6;

        ComputeShader meshCS = settings.MeshComputeShader;

        uint[] kernelThreadGroupSizes = new uint[3];
        int[] threadGroups = new int[2];

        // Kernel to execute.
        int meshKernel = meshCS.FindKernel("Mesh");

        // Set variables.
        meshCS.SetInt("numVertsPerLine_ui", numVertsPerLineI);
        meshCS.SetFloat("numVertsPerLine_f", numVertsPerLineF);

        // Create buffers.
        ComputeBuffer heightmapBuffer = new ComputeBuffer(numVerts, sizeof(float));
        ComputeBuffer debugIntegers = new ComputeBuffer(numVerts, sizeof(int));
        //   Vector2 per thread.
        ComputeBuffer uvs = new ComputeBuffer(numVerts, Marshal.SizeOf(typeof(Vector2)));
        //   Vector3 per thread
        ComputeBuffer vertices = new ComputeBuffer(numVerts, Marshal.SizeOf(typeof(Vector3)));
        ComputeBuffer vertexNormals = new ComputeBuffer(numVerts, Marshal.SizeOf(typeof(Vector3)));
        ComputeBuffer triangleNormals = new ComputeBuffer(numVerts, Marshal.SizeOf(typeof(Vector3)) * 2);
        //   Two triangles per vertex = six vertices per thread.
        ComputeBuffer triangles = new ComputeBuffer(numTriangles, sizeof(int));

        // Set buffers.
        heightmapBuffer.SetData(_heightMap);

        meshCS.SetBuffer(meshKernel, "uvs", uvs);
        meshCS.SetBuffer(meshKernel, "vertexNormals", vertexNormals);
        meshCS.SetBuffer(meshKernel, "triangleNormals", triangleNormals);
        meshCS.SetBuffer(meshKernel, "vertices", vertices);
        meshCS.SetBuffer(meshKernel, "triangles", triangles);
        meshCS.SetBuffer(meshKernel, "heightmap", heightmapBuffer);
        meshCS.SetBuffer(meshKernel, "debugIntegers", debugIntegers);

        // Kernel config 
        meshCS.GetKernelThreadGroupSizes(meshKernel, out kernelThreadGroupSizes[0], out kernelThreadGroupSizes[1], out kernelThreadGroupSizes[2]);

        threadGroups[0] = Mathf.CeilToInt(numVertsPerLineF / kernelThreadGroupSizes[0]);
        threadGroups[1] = Mathf.CeilToInt(numVertsPerLineF / kernelThreadGroupSizes[1]);

        // Call kernel
        meshCS.Dispatch(meshKernel, threadGroups[0], threadGroups[1], 1);

        // Get result
        _mesh = new Mesh();

        Vector2[] uvAux = new Vector2[numVerts];
        Vector3[] normalsAux = new Vector3[numVerts];
        Vector3[] verticesAux = new Vector3[numVerts];
        int[] trianglesAux = new int[numTriangles];
        int[] debugIntegersAux = new int[numVerts];

        uvs.GetData(uvAux);
        vertices.GetData(verticesAux);
        vertexNormals.GetData(normalsAux);
        triangles.GetData(trianglesAux);
        debugIntegers.GetData(debugIntegersAux);

        /*Debug.Log($"Description \n" +
            $"A {verticesAux[30531]} \n" +
            $"B {verticesAux[30723]} \n" +
            $"C {verticesAux[30724]} \n" +
            $"AB {normalsAux[30531]}");

        Debug.Log(debugIntegersAux[30531]);*/

        _mesh.vertices = verticesAux;
        _mesh.triangles = trianglesAux;
        _mesh.normals = normalsAux;
        _mesh.uv = uvAux;

        // Free memory
        uvs.Dispose();
        vertices.Dispose();
        vertexNormals.Dispose();
        triangles.Dispose();
        triangleNormals.Dispose();
        heightmapBuffer.Dispose();
        debugIntegers.Dispose();

        TerrainGenerator.AddTime(Time.realtimeSinceStartup - startTime, 1);

        return _mesh;
    }

    private struct Coord
    {
        public readonly int x;
        public readonly int y;

        public Coord(int x, int y)
        {
            this.x = x;
            this.y = y;
        }
    }
}