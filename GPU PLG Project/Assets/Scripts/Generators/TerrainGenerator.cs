using System.Collections.Generic;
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

    //private void OnDrawGizmos()
    //{
    //    for (int i = 1000; i < 3000; i++)
    //    {
    //        // Gizmos.DrawSphere(vertex, 0.1f);
    //        Handles.Label(_chunkList[0]._mesh.vertices[i], $"{i}");
    //    }
    //}

    public void DrawTexture(Texture2D texture)
    {
        _textureRender.sharedMaterial.mainTexture = texture;
        _textureRender.transform.localScale = new Vector3(texture.width, 1, texture.height) / 10f;

        _textureRender.gameObject.SetActive(true);
        _meshFilter.gameObject.SetActive(false);
    }
}