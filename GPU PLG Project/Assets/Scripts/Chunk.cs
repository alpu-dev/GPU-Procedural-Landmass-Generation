using UnityEngine;

public class Chunk
{
    public Vector2 TopLeftCorner;
    public Mesh _mesh;

    private GameObject _meshObject;
    private MeshRenderer _meshRenderer;
    private MeshFilter _meshFilter;
    private Settings _settings;

    public Chunk(Settings settings, Vector2 topLeftCornet, Transform parent, Material material)
    {
        TopLeftCorner = topLeftCornet;
        _settings = settings;

        // Creates chunk GameObject
        /*_meshObject = new GameObject("Terrain Chunk");
        _meshRenderer = _meshObject.AddComponent<MeshRenderer>();
        _meshFilter = _meshObject.AddComponent<MeshFilter>();
        _meshRenderer.material = material;

        _meshObject.transform.position = new Vector3(topLeftCornet.x, 0, topLeftCornet.y);
        _meshObject.transform.parent = parent;*/
    }

    public void GenerateChunk()
    {
        _mesh = MeshGenerator.GenerateMesh(_settings, TopLeftCorner);
        //_meshFilter.sharedMesh = _mesh;

        _mesh.Clear();

        //_meshRenderer.gameObject.SetActive(false);
        //_meshFilter.gameObject.SetActive(true);
    }

    public void DestroyChunk()
    {
        Object.Destroy(_meshObject);
    }
}
