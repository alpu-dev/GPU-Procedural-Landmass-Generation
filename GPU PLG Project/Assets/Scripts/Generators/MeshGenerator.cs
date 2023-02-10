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
        _mesh = new Mesh();

        float numVertsPerLine_f = settings.ChunkSize;
        int numVertsPerLine = settings.ChunkSize;
        int numVerts = (int)System.Math.Pow(numVertsPerLine, 2);

        // Contiene coordenadas de textura entre 0 y 1.
        // Se accede con el VertexIdx.
        Vector2[] uvs = new Vector2[numVerts];
        // Contiene la normal del triángulo al que pertenece.
        // Se accede con el VertexIdx.
        Vector3[] normals = new Vector3[numVerts];
        // Contiene la posición de los vértices.
        // Se accede con el VertexIdx.
        Vector3[] vertices = new Vector3[numVerts];
        // Contiene los índices de los vértices que forman los triángulos.
        // Se accede con su propio índice. Cada 3 es un triángulo.
        int[] triangles = new int[(int)Mathf.Pow(numVertsPerLine - 1, 2) * 6];

        _heightMap = HeightMapGenerator.GenerateHeightMap(settings, TopLeftCorner);

        int trianglesIdx = 0;
        int vertexIdx = 0;

        for (int y = 0; y < numVertsPerLine; y++)
        {
            for (int x = 0; x < numVertsPerLine; x++)
            {
                vertexIdx = x + y * numVertsPerLine;

                // Puede que la X y Z de los vértices no sean los índices de los hilos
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

        return _mesh;
    }

    public static Mesh GetHeightArrayGPU(Settings settings, Vector2 TopLeftCorner)
    {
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
        int meshNormalsKernel = meshCS.FindKernel("MeshNormals");

        // Set variables.
        meshCS.SetInt("numVertsPerLine_ui", numVertsPerLineI);
        meshCS.SetFloat("numVertsPerLine_f", numVertsPerLineF);

        // Create buffers.
        ComputeBuffer heightmapBuffer = new ComputeBuffer(numVerts, sizeof(float));
        //   Vector2 per thread.
        ComputeBuffer uvs = new ComputeBuffer(numVerts, Marshal.SizeOf(typeof(Vector2)));
        //   Vector3 per thread
        ComputeBuffer normals = new ComputeBuffer(numVerts, Marshal.SizeOf(typeof(Vector3))); // Puede que esto sea igual al número de triángulos
        ComputeBuffer vertices = new ComputeBuffer(numVerts, Marshal.SizeOf(typeof(Vector3)));
        //   Two triangles per vertex = six vertices per thread.
        ComputeBuffer triangles = new ComputeBuffer(numTriangles, sizeof(int));


        // int[] testTriangles = new int[numTriangles];
        // for (int i = 0; i < numTriangles; i++)
        // {
        //     testTriangles[i] = i;
        // }

        // Set buffers.
        heightmapBuffer.SetData(_heightMap);
        // triangles.SetData(testTriangles);

        meshCS.SetBuffer(meshKernel, "uvs", uvs);
        meshCS.SetBuffer(meshKernel, "normals", normals);
        meshCS.SetBuffer(meshKernel, "vertices", vertices);
        meshCS.SetBuffer(meshKernel, "triangles", triangles);
        meshCS.SetBuffer(meshKernel, "heightmap", heightmapBuffer);

        // Mesh kernel config 
        meshCS.GetKernelThreadGroupSizes(meshKernel, out kernelThreadGroupSizes[0], out kernelThreadGroupSizes[1], out kernelThreadGroupSizes[2]);

        threadGroups[0] = Mathf.CeilToInt(numVertsPerLineI / kernelThreadGroupSizes[0]);
        threadGroups[1] = Mathf.CeilToInt(numVertsPerLineI / kernelThreadGroupSizes[1]);

        Debug.Log($"Thread number: {kernelThreadGroupSizes[0] * kernelThreadGroupSizes[1] * threadGroups[0] * threadGroups[1]}");
        Debug.Log($"Vertices buffer: {numVerts}");
        Debug.Log($"Triangles buffer: {numTriangles}");

        // Call kernel
        meshCS.Dispatch(meshKernel, threadGroups[0], threadGroups[1], 1);


        // Set buffers.
        heightmapBuffer.SetData(_heightMap);

        meshCS.SetBuffer(meshNormalsKernel, "normals", normals);
        meshCS.SetBuffer(meshNormalsKernel, "vertices", vertices);
        meshCS.SetBuffer(meshNormalsKernel, "triangles", triangles);

        // Mesh Normals kernel config 
        meshCS.GetKernelThreadGroupSizes(meshNormalsKernel, out kernelThreadGroupSizes[0], out kernelThreadGroupSizes[1], out kernelThreadGroupSizes[2]);

        threadGroups[0] = Mathf.CeilToInt(numTriangles / kernelThreadGroupSizes[0]) + 1;
        threadGroups[1] = Mathf.CeilToInt(numTriangles / kernelThreadGroupSizes[1]) + 1;

        // Call kernel
        meshCS.Dispatch(meshNormalsKernel, threadGroups[0], threadGroups[1], 1);


        // Get result
        _mesh = new Mesh();

        Vector2[] uvAux = new Vector2[numVerts];
        Vector3[] normalsAux = new Vector3[numVerts];
        Vector3[] verticesAux = new Vector3[numVerts];
        int[] trianglesAux = new int[numTriangles];

        uvs.GetData(uvAux);
        normals.GetData(normalsAux);
        vertices.GetData(verticesAux);
        triangles.GetData(trianglesAux);

        _mesh.vertices = verticesAux;
        _mesh.triangles = trianglesAux;
        _mesh.normals = normalsAux;
        _mesh.uv = uvAux;

        // Free memory
        uvs.Dispose();
        normals.Dispose();
        vertices.Dispose();
        triangles.Dispose();
        heightmapBuffer.Dispose();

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