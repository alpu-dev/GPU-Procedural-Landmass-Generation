using UnityEngine;

public static class MeshGenerator
{
    public static MeshData GenerateTerrainMesh(Settings settings, float[] heightMap, int levelOfDetail)
    {
        Settings.Mode mode = settings.meshGenerationMode;
        if (mode == Settings.Mode.CPU) return GenerateTerrainMeshCPU(settings, heightMap, levelOfDetail);
        if (mode == Settings.Mode.GPU) return GenerateTerrainMeshGPU(settings, heightMap, levelOfDetail);
        else return new MeshData(0, 0, false);
    }

    public static MeshData GenerateTerrainMeshCPU(Settings settings, float[] heightMap, int levelOfDetail)
    {
        int skipIncrement = (levelOfDetail == 0) ? 1 : levelOfDetail * 2;
        int numVertsPerLine = settings.meshSettings.numVertsPerLine;

        Vector2 topLeft = new Vector2(-1, 1) * settings.meshSettings.meshWorldSize / 2f;

        MeshData meshData = new MeshData(numVertsPerLine, skipIncrement, settings.meshSettings.useFlatShading);

        int[] vertexIndicesMap = new int[numVertsPerLine * numVertsPerLine];
        int meshVertexIndex = 0;
        int outOfMeshVertexIndex = -1;

        for (int y = 0; y < numVertsPerLine; y++)
        {
            for (int x = 0; x < numVertsPerLine; x++)
            {
                bool isOutOfMeshVertex = y == 0 || y == numVertsPerLine - 1 || x == 0 || x == numVertsPerLine - 1;
                bool isSkippedVertex = x > 2 && x < numVertsPerLine - 3 && y > 2 && y < numVertsPerLine - 3 && ((x - 2) % skipIncrement != 0 || (y - 2) % skipIncrement != 0);

                if (isOutOfMeshVertex) vertexIndicesMap[x + y * numVertsPerLine] = outOfMeshVertexIndex--;
                else if (!isSkippedVertex) vertexIndicesMap[x + y * numVertsPerLine] = meshVertexIndex++;
            }
        }

        for (int y = 0; y < numVertsPerLine; y++)
        {
            for (int x = 0; x < numVertsPerLine; x++)
            {
                bool isSkippedVertex = x > 2 && x < numVertsPerLine - 3 && y > 2 && y < numVertsPerLine - 3 && ((x - 2) % skipIncrement != 0 || (y - 2) % skipIncrement != 0);

                if (!isSkippedVertex)
                {
                    bool isOutOfMeshVertex = y == 0 || y == numVertsPerLine - 1 || x == 0 || x == numVertsPerLine - 1;
                    bool isMeshEdgeVertex = (y == 1 || y == numVertsPerLine - 2 || x == 1 || x == numVertsPerLine - 2) && !isOutOfMeshVertex;
                    bool isMainVertex = (x - 2) % skipIncrement == 0 && (y - 2) % skipIncrement == 0 && !isOutOfMeshVertex && !isMeshEdgeVertex;
                    bool isEdgeConnectionVertex = (y == 2 || y == numVertsPerLine - 3 || x == 2 || x == numVertsPerLine - 3) && !isOutOfMeshVertex && !isMeshEdgeVertex && !isMainVertex;

                    int vertexIndex = vertexIndicesMap[x + y * numVertsPerLine];
                    Vector2 percent = new Vector2(x - 1, y - 1) / (numVertsPerLine - 3);
                    Vector2 vertexPosition2D = topLeft + new Vector2(percent.x, -percent.y) * settings.meshSettings.meshWorldSize;
                    float height = heightMap[x + y * numVertsPerLine];

                    if (isEdgeConnectionVertex)
                    {
                        bool isVertical = x == 2 || x == numVertsPerLine - 3;
                        int dstToMainVertexA = (isVertical ? y - 2 : x - 2) % skipIncrement;
                        int dstToMainVertexB = skipIncrement - dstToMainVertexA;
                        float dstPercentFromAToB = dstToMainVertexA / (float)skipIncrement;

                        Coord coordA = new Coord(isVertical ? x : x - dstToMainVertexA, isVertical ? y - dstToMainVertexA : y);
                        Coord coordB = new Coord(isVertical ? x : x + dstToMainVertexB, isVertical ? y + dstToMainVertexB : y);

                        float heightMainVertexA = heightMap[coordA.x + coordA.y * numVertsPerLine];
                        float heightMainVertexB = heightMap[coordA.x + coordA.y * numVertsPerLine];

                        height = heightMainVertexA * (1 - dstPercentFromAToB) + heightMainVertexB * dstPercentFromAToB;

                        EdgeConnectionVertexData edgeConnectionVertexData = new EdgeConnectionVertexData(vertexIndex, vertexIndicesMap[coordA.x + coordA.y * numVertsPerLine], vertexIndicesMap[coordA.x + coordA.y * numVertsPerLine], dstPercentFromAToB);
                        meshData.DeclareEdgeConnectionVertex(edgeConnectionVertexData);
                    }

                    meshData.AddVertex(new Vector3(vertexPosition2D.x, height, vertexPosition2D.y), percent, vertexIndex);

                    bool createTriangle = x < numVertsPerLine - 1 && y < numVertsPerLine - 1 && (!isEdgeConnectionVertex || (x != 2 && y != 2));

                    if (createTriangle)
                    {
                        int currentIncrement = (isMainVertex && x != numVertsPerLine - 3 && y != numVertsPerLine - 3) ? skipIncrement : 1;

                        int a = vertexIndicesMap[x + y * numVertsPerLine];
                        int b = vertexIndicesMap[(x + currentIncrement) + y * numVertsPerLine];
                        int c = vertexIndicesMap[x + (y + currentIncrement) * numVertsPerLine];
                        int d = vertexIndicesMap[(x + currentIncrement) + (y + currentIncrement) * numVertsPerLine];
                        meshData.AddTriangle(a, d, c);
                        meshData.AddTriangle(d, a, b);
                    }
                }
            }
        }

        meshData.ProcessMesh();

        return meshData;
    }

    public static MeshData GenerateTerrainMeshGPU(Settings settings, float[] heightMap, int levelOfDetail)
    {
        int numVertsPerLine = settings.meshSettings.numVertsPerLine;
        int meshVertexIndex = 0;
        int outOfMeshVertexIndex = -1;
        int skipIncrement = (levelOfDetail == 0) ? 1 : levelOfDetail * 2;
        MeshData meshData = new MeshData(numVertsPerLine, skipIncrement, false);

        int[] vertexIndicesMap = new int[numVertsPerLine * numVertsPerLine];

        for (int y = 0; y < numVertsPerLine; y++)
        {
            for (int x = 0; x < numVertsPerLine; x++)
            {
                bool isOutOfMeshVertex = y == 0 || y == numVertsPerLine - 1 || x == 0 || x == numVertsPerLine - 1;
                bool isSkippedVertex = x > 2 && x < numVertsPerLine - 3 && y > 2 && y < numVertsPerLine - 3 && ((x - 2) % skipIncrement != 0 || (y - 2) % skipIncrement != 0);

                if (isOutOfMeshVertex) vertexIndicesMap[x + y * numVertsPerLine] = outOfMeshVertexIndex--;
                else if (!isSkippedVertex) vertexIndicesMap[x + y * numVertsPerLine] = meshVertexIndex++;
            }
        }

        ComputeShader meshCS = settings.computeShaders.mesh;

        // Kernel to execute
        int kernel = meshCS.FindKernel("Mesh");

        // Set variables
        meshCS.SetInt("skipIncrement", skipIncrement);
        meshCS.SetInt("numVertsPerLine", numVertsPerLine);

        // Create buffers
        ComputeBuffer heightmapBuffer = new ComputeBuffer(heightMap.Length, sizeof(float));
        ComputeBuffer vertexIndicesMapBuffer = new ComputeBuffer(vertexIndicesMap.Length, sizeof(int));

        ComputeBuffer trianglesBuffer = new ComputeBuffer(meshData.triangles.Length, sizeof(int));
        ComputeBuffer verticesBuffer = new ComputeBuffer(meshData.vertices.Length, sizeof(int) * 3);
        ComputeBuffer uvsBuffer = new ComputeBuffer(meshData.uvs.Length, sizeof(int) * 2);
        ComputeBuffer bakedNormalsBuffer = new ComputeBuffer(meshData.bakedNormals.Length, sizeof(int) * 3);
        ComputeBuffer outOfMeshVerticesBuffer = new ComputeBuffer(meshData.outOfMeshVertices.Length, sizeof(float) * 3);
        ComputeBuffer outOfMeshTrianglesBuffer = new ComputeBuffer(meshData.outOfMeshTriangles.Length, sizeof(int));

        // Set buffers
        heightmapBuffer.SetData(heightMap);
        vertexIndicesMapBuffer.SetData(vertexIndicesMap);

        trianglesBuffer.SetData(meshData.triangles);
        verticesBuffer.SetData(meshData.vertices);
        uvsBuffer.SetData(meshData.uvs);
        bakedNormalsBuffer.SetData(meshData.bakedNormals);
        outOfMeshVerticesBuffer.SetData(meshData.outOfMeshVertices);
        outOfMeshTrianglesBuffer.SetData(meshData.outOfMeshTriangles);

        meshCS.SetBuffer(kernel, "heightMap", heightmapBuffer);
        meshCS.SetBuffer(kernel, "vertexIndicesMap", vertexIndicesMapBuffer);

        meshCS.SetBuffer(kernel, "triangles", trianglesBuffer);
        meshCS.SetBuffer(kernel, "vertices", verticesBuffer);
        meshCS.SetBuffer(kernel, "uvs", uvsBuffer);
        meshCS.SetBuffer(kernel, "bakedNormals", bakedNormalsBuffer);
        meshCS.SetBuffer(kernel, "outOfMeshVertices", outOfMeshVerticesBuffer);
        meshCS.SetBuffer(kernel, "outOfMeshTriangles", outOfMeshTrianglesBuffer);

        // Kernel config 
        uint[] kernelThreadGroupSizes = new uint[3];
        meshCS.GetKernelThreadGroupSizes(kernel, out kernelThreadGroupSizes[0], out kernelThreadGroupSizes[1], out kernelThreadGroupSizes[2]);

        int[] threadGroups = {Mathf.CeilToInt(numVertsPerLine / kernelThreadGroupSizes[0]) + 1,
                              Mathf.CeilToInt(numVertsPerLine / kernelThreadGroupSizes[1]) + 1};

        meshCS.SetInts("groupDim", threadGroups);

        // Call kernel
        meshCS.Dispatch(kernel, threadGroups[0], threadGroups[1], 1);

        // Get result
        vertexIndicesMapBuffer.GetData(vertexIndicesMap);

        trianglesBuffer.GetData(meshData.triangles);
        verticesBuffer.GetData(meshData.vertices);
        uvsBuffer.GetData(meshData.uvs);
        bakedNormalsBuffer.GetData(meshData.bakedNormals);
        outOfMeshVerticesBuffer.GetData(meshData.outOfMeshVertices);
        outOfMeshTrianglesBuffer.GetData(meshData.outOfMeshTriangles);

        // Free memory
        heightmapBuffer.Dispose();
        vertexIndicesMapBuffer.Dispose();
        trianglesBuffer.Dispose();
        verticesBuffer.Dispose();
        uvsBuffer.Dispose();
        bakedNormalsBuffer.Dispose();
        outOfMeshVerticesBuffer.Dispose();
        outOfMeshTrianglesBuffer.Dispose();

        meshData.ProcessMesh();
        return meshData;
    }

    public struct Coord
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

public class EdgeConnectionVertexData
{
    public int vertexIndex;
    public int mainVertexAIndex;
    public int mainVertexBIndex;
    public float dstPercentFromAToB;

    public EdgeConnectionVertexData(int vertexIndex, int mainVertexAIndex, int mainVertexBIndex, float dstPercentFromAToB)
    {
        this.vertexIndex = vertexIndex;
        this.mainVertexAIndex = mainVertexAIndex;
        this.mainVertexBIndex = mainVertexBIndex;
        this.dstPercentFromAToB = dstPercentFromAToB;
    }
}

public class MeshData
{
    public int[] triangles;
    public Vector3[] vertices;
    public Vector2[] uvs;
    public Vector3[] bakedNormals;

    public Vector3[] outOfMeshVertices;
    public int[] outOfMeshTriangles;

    int triangleIndex;
    int outOfMeshTriangleIndex;

    EdgeConnectionVertexData[] edgeConnectionVertices;
    int edgeConnectionVertexIndex;

    bool useFlatShading;

    public MeshData(int numVertsPerLine, int skipIncrement, bool useFlatShading)
    {
        this.useFlatShading = useFlatShading;

        int numMeshEdgeVertices = (numVertsPerLine - 2) * 4 - 4;
        int numEdgeConnectionVertices = (skipIncrement - 1) * (numVertsPerLine - 5) / skipIncrement * 4;
        int numMainVerticesPerLine = (numVertsPerLine - 5) / skipIncrement + 1;
        int numMainVertices = numMainVerticesPerLine * numMainVerticesPerLine;

        vertices = new Vector3[numMeshEdgeVertices + numEdgeConnectionVertices + numMainVertices];
        uvs = new Vector2[vertices.Length];
        edgeConnectionVertices = new EdgeConnectionVertexData[numEdgeConnectionVertices];

        int numMeshEdgeTriangles = 8 * (numVertsPerLine - 4);
        int numMainTriangles = (numMainVerticesPerLine - 1) * (numMainVerticesPerLine - 1) * 2;
        triangles = new int[(numMeshEdgeTriangles + numMainTriangles) * 3];

        outOfMeshVertices = new Vector3[numVertsPerLine * 4 - 4];
        outOfMeshTriangles = new int[24 * (numVertsPerLine - 2)];
    }

    public void AddVertex(Vector3 vertexPosition, Vector2 uv, int vertexIndex)
    {
        if (vertexIndex < 0)
        {
            outOfMeshVertices[-vertexIndex - 1] = vertexPosition;
        }
        else
        {
            vertices[vertexIndex] = vertexPosition;
            uvs[vertexIndex] = uv;
        }
    }

    public void AddTriangle(int a, int b, int c)
    {
        if (a < 0 || b < 0 || c < 0)
        {
            outOfMeshTriangles[outOfMeshTriangleIndex] = a;
            outOfMeshTriangles[outOfMeshTriangleIndex + 1] = b;
            outOfMeshTriangles[outOfMeshTriangleIndex + 2] = c;
            outOfMeshTriangleIndex += 3;
        }
        else
        {
            triangles[triangleIndex] = a;
            triangles[triangleIndex + 1] = b;
            triangles[triangleIndex + 2] = c;
            triangleIndex += 3;
        }
    }

    public void DeclareEdgeConnectionVertex(EdgeConnectionVertexData edgeConnectionVertexData)
    {
        edgeConnectionVertices[edgeConnectionVertexIndex] = edgeConnectionVertexData;
        edgeConnectionVertexIndex++;
    }

    void CalculateNormals()
    {
        Vector3[] vertexNormals = new Vector3[vertices.Length];
        int triangleCount = triangles.Length / 3;
        for (int i = 0; i < triangleCount; i++)
        {
            int normalTriangleIndex = i * 3;
            int vertexIndexA = triangles[normalTriangleIndex];
            int vertexIndexB = triangles[normalTriangleIndex + 1];
            int vertexIndexC = triangles[normalTriangleIndex + 2];

            Vector3 triangleNormal = SurfaceNormalFromIndices(vertexIndexA, vertexIndexB, vertexIndexC);
            vertexNormals[vertexIndexA] += triangleNormal;
            vertexNormals[vertexIndexB] += triangleNormal;
            vertexNormals[vertexIndexC] += triangleNormal;
        }

        int borderTriangleCount = outOfMeshTriangles.Length / 3;
        for (int i = 0; i < borderTriangleCount; i++)
        {
            int normalTriangleIndex = i * 3;
            int vertexIndexA = outOfMeshTriangles[normalTriangleIndex];
            int vertexIndexB = outOfMeshTriangles[normalTriangleIndex + 1];
            int vertexIndexC = outOfMeshTriangles[normalTriangleIndex + 2];

            Vector3 triangleNormal = SurfaceNormalFromIndices(vertexIndexA, vertexIndexB, vertexIndexC);
            if (vertexIndexA >= 0)
            {
                vertexNormals[vertexIndexA] += triangleNormal;
            }
            if (vertexIndexB >= 0)
            {
                vertexNormals[vertexIndexB] += triangleNormal;
            }
            if (vertexIndexC >= 0)
            {
                vertexNormals[vertexIndexC] += triangleNormal;
            }
        }

        for (int i = 0; i < vertexNormals.Length; i++)
        {
            vertexNormals[i].Normalize();
        }

        bakedNormals = vertexNormals;
    }


    void ProcessEdgeConnectionVertices()
    {
        foreach (EdgeConnectionVertexData e in edgeConnectionVertices)
        {
            bakedNormals[e.vertexIndex] = bakedNormals[e.mainVertexAIndex] * (1 - e.dstPercentFromAToB) + bakedNormals[e.mainVertexBIndex] * e.dstPercentFromAToB;
        }
    }

    Vector3 SurfaceNormalFromIndices(int indexA, int indexB, int indexC)
    {
        Vector3 pointA = (indexA < 0) ? outOfMeshVertices[-indexA - 1] : vertices[indexA];
        Vector3 pointB = (indexB < 0) ? outOfMeshVertices[-indexB - 1] : vertices[indexB];
        Vector3 pointC = (indexC < 0) ? outOfMeshVertices[-indexC - 1] : vertices[indexC];

        Vector3 sideAB = pointB - pointA;
        Vector3 sideAC = pointC - pointA;
        return Vector3.Cross(sideAB, sideAC).normalized;
    }

    public void ProcessMesh()
    {
        if (useFlatShading)
        {
            FlatShading();
        }
        else
        {
            CalculateNormals();
            ProcessEdgeConnectionVertices();
        }
    }

    void FlatShading()
    {
        Vector3[] flatShadedVertices = new Vector3[triangles.Length];
        Vector2[] flatShadedUvs = new Vector2[triangles.Length];

        for (int i = 0; i < triangles.Length; i++)
        {
            flatShadedVertices[i] = vertices[triangles[i]];
            flatShadedUvs[i] = uvs[triangles[i]];
            triangles[i] = i;
        }

        vertices = flatShadedVertices;
        uvs = flatShadedUvs;
    }

    public Mesh CreateMesh()
    {
        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;

        if (useFlatShading)
        {
            mesh.RecalculateNormals();
        }
        else
        {
            mesh.normals = bakedNormals;
        }
        return mesh;
    }
}