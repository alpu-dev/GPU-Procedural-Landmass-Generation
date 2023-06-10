using System.Collections.Generic;
using UnityEngine;

public class TerrainGenerator : MonoBehaviour
{
    public enum BenchmarkMode { None, GeneralBenchmark, FineBenchmark };

    public static TerrainGenerator Instance;

    [SerializeField]
    private Settings _settings;
    public Material TerrainMaterial;

    [Header("Benchmark")]
    public bool _generalBenchmark;
    [SerializeField]
    private GeneralBenchmarking _generalBenchmarking;

    [Space(10)]
    public bool _fineBenchmark;
    [SerializeField]
    private FineBenchmarking _fineBenchmarking;

    private Renderer _textureRender;
    private MeshFilter _meshFilter;

    private List<Chunk> _chunkList;

    public bool IsGeneralBenchmark
    {
        get
        {
            return _generalBenchmark;
        }
    }

    public bool IsFineBenchmark
    {
        get
        {
            return _fineBenchmark;
        }
    }

    private void Start()
    {
        _chunkList = new List<Chunk>();
        GenerateTerrain();
    }

    public void GenerateTerrain()
    {
        if (Instance != this)
        {
            DestroyImmediate(Instance);
            Instance = this;
        }

        _settings.textureData.ApplyToMaterial(TerrainMaterial, _settings);
        _settings.textureData.UpdateMeshHeights(TerrainMaterial, _settings);

        while (transform.childCount > 0) DestroyImmediate(transform.GetChild(0).gameObject);

        _chunkList = new List<Chunk>();

        if (IsGeneralBenchmark)
        {
            _generalBenchmarking.Benchmark();
        }
        else
        {
            GenerateChunks();
        }
    }

    private void GenerateChunks()
    {
        int size = _settings.ChunkSize;

        for (int y = 0; y < _settings.GridSize; y++)
        {
            for (int x = 0; x < _settings.GridSize; x++)
            {
                _chunkList.Add(new Chunk(_settings, new Vector2(x * (size - 1), y * (size - 1)), transform, TerrainMaterial, BenchmarkMode.None));
                _chunkList[x + y * _settings.GridSize].GenerateChunk();
            }
        }
    }

    public void AddTime(float time, int mode)
    {
        if (IsGeneralBenchmark)
        {
            _generalBenchmarking.AddTime(time, mode);
        }
        else if (IsFineBenchmark)
        {
            _fineBenchmarking.AddTime(time, mode);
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