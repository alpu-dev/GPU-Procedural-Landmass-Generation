using UnityEngine;
using static TerrainGenerator;

public class Chunk
{
    public Vector2 TopLeftCorner;
    public Mesh _mesh;

    private BenchmarkMode _benchmarkMode;
    private GameObject _meshObject;
    private MeshRenderer _meshRenderer;
    private MeshFilter _meshFilter;
    private Settings _settings;

    public Chunk(Settings settings, Vector2 topLeftCornet, Transform parent, Material material, BenchmarkMode benchmarkMode)
    {
        TopLeftCorner = topLeftCornet;
        _benchmarkMode = benchmarkMode;
        _settings = settings;

        if (benchmarkMode == BenchmarkMode.None)
        {
            // Creates chunk GameObject
            _meshObject = new GameObject("Terrain Chunk");
            _meshRenderer = _meshObject.AddComponent<MeshRenderer>();
            _meshFilter = _meshObject.AddComponent<MeshFilter>();
            _meshRenderer.material = material;

            _meshObject.transform.position = new Vector3(topLeftCornet.x, 0, topLeftCornet.y);
            _meshObject.transform.parent = parent;
        }
    }

    public void GenerateChunk()
    {
        _mesh = MeshGenerator.GenerateMesh(_settings, TopLeftCorner);

        if (_benchmarkMode == BenchmarkMode.None)
        {
            _meshFilter.sharedMesh = _mesh;

            _meshRenderer.gameObject.SetActive(false);
            _meshFilter.gameObject.SetActive(true);
        }
        else
        {
            _mesh.Clear();
        }
    }

    public void DestroyChunk()
    {
        Object.DestroyImmediate(_meshObject);
    }
}
