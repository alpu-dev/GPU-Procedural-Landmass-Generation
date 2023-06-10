using UnityEngine;

[CreateAssetMenu()]
public class Settings : ScriptableObject
{
    public enum GenerationMode { CPU, GPU };

    [Header("Generation modes")]
    [InspectorName("Mesh")]
    public GenerationMode meshGenerationMode;
    [InspectorName("Height Map")]
    public GenerationMode heightMapGenerationMode;
    [InspectorName("Noise")]
    public GenerationMode noiseGenerationMode;

    [Space(10)]
    [Header("Mesh settings")]
    public int GridSize;
    [Range(0, numSupportedChunkSizes - 1)]
    public int ChunkSizeIndex;
    public const int numSupportedChunkSizes = 8;
    public static readonly int[] SupportedChunkSizes = { 32, 64, 96, 128, 160, 192, 224, 256 };

    [Space(10)]
    [Header("Height map settings")]
    public AnimationCurve heightCurve;
    public float heightMultiplier;

    [Space(10)]
    [Header("Noise settings")]
    public float scale = 50;
    [Range(2, 12)]
    public int octaves = 6;
    [Range(0, 1)]
    public float persistance = .6f;
    public float lacunarity = 2;

    public int seed;
    public Vector2 offset;

    [Space(10)]
    [Header("Shaders")]
    public ComputeShader MeshComputeShader;
    public ComputeShader HeightMapComputeShader;
    public ComputeShader NoiseComputeShader;
    public TextureData textureData;

    public event System.Action OnValuesUpdated;

    /// <summary>
    /// Number of vertices of one of the dimensions of the square.
    /// </summary>
    public int ChunkSize
    {
        get
        {
            return SupportedChunkSizes[ChunkSizeIndex];
        }
    }

    /// <summary>
    /// Returns height's minimum value
    /// </summary>
    public float minHeight
    {
        get
        {
            return heightMultiplier * heightCurve.Evaluate(0);
        }
    }

    /// <summary>
    /// Returns height's maximum value
    /// </summary>
    public float maxHeight
    {
        get
        {
            return heightMultiplier * heightCurve.Evaluate(1);
        }

    }
#if UNITY_EDITOR
    protected virtual void OnValidate()
    {
        UnityEditor.EditorApplication.update += NotifyOfUpdatedValues;
    }

    public void NotifyOfUpdatedValues()
    {
        UnityEditor.EditorApplication.update -= NotifyOfUpdatedValues;

        //OnValuesUpdated += FindObjectOfType<TerrainGenerator>().GenerateTerrain;

        if (OnValuesUpdated != null)
        {
            OnValuesUpdated();
        }
    }

#endif
}