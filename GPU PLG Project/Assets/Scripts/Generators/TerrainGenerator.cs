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

    public void GenerateTerrain()
    {
        // foreach (Vector3 vertex in chunk._mesh.vertices)
        // {
        //     // Gizmos.DrawSphere(vertex, 0.1f);
        //     Handles.Label(vertex, $"{i}");
        //     i++;
        // }

        _settings.textureData.ApplyToMaterial(terrainMaterial, _settings);
        _settings.textureData.UpdateMeshHeights(terrainMaterial, _settings);

        while (transform.childCount > 0) GameObject.DestroyImmediate(transform.GetChild(0).gameObject);

        _chunkList = new List<Chunk>();

        int size = _settings.ChunkSize;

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