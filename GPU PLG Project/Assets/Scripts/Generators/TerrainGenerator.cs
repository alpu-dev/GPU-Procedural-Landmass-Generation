using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class TerrainGenerator : MonoBehaviour
{
    public int GridSize;

    [SerializeField]
    private Settings _settings;
    private Renderer _textureRender;
    private MeshFilter _meshFilter;
    public Material terrainMaterial;

    private List<Chunk> _chunkList;

    private void Start()
    {
        _chunkList = new List<Chunk>();
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;

        foreach (Chunk chunk in _chunkList)
        {
            int i = 0;

            foreach (Vector3 vertex in chunk._mesh.vertices)
            {
                // Gizmos.DrawSphere(vertex, 0.1f);
                Handles.Label(vertex, $"{i}");
                i++;
            }

            // for (int i = 0; i < chunk._mesh.triangles.Length / 2; i++)
            // {
            //     var p1 = chunk._mesh.vertices[chunk._mesh.triangles[2 * i]];
            //     var p2 = chunk._mesh.vertices[chunk._mesh.triangles[(2 * i) + 1]];
            //     var thickness = 3;
            //     Handles.DrawBezier(p1, p2, p1, p2, Color.red, null, thickness);
            // }
        }
    }

    public void GenerateTerrain()
    {
        _settings.textureData.ApplyToMaterial(terrainMaterial, _settings);
        _settings.textureData.UpdateMeshHeights(terrainMaterial, _settings);

        // Change to optimize, check for crated chunks isntead of destroy the list
        if (_chunkList != null)
            foreach (var Chunk in _chunkList)
                Chunk.DestroyChunk();

        _chunkList = new List<Chunk>();

        int size = _settings.ChunkSize;

        Debug.Log($"Chunk line {size}");
        Debug.Log($"Chunk size {size * size}");

        for (int y = 0; y < GridSize; y++)
            for (int x = 0; x < GridSize; x++)
            {
                _chunkList.Add(new Chunk(_settings, new Vector2(x * (size - 1), y * (size - 1)), transform, terrainMaterial));
                _chunkList[x + y * GridSize].GenerateChunk();
            }
    }

    public void DrawTexture(Texture2D texture)
    {
        _textureRender.sharedMaterial.mainTexture = texture;
        _textureRender.transform.localScale = new Vector3(texture.width, 1, texture.height) / 10f;

        _textureRender.gameObject.SetActive(true);
        _meshFilter.gameObject.SetActive(false);
    }
}