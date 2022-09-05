using UnityEngine;

[CreateAssetMenu()]
public class Settings : ScriptableObject
{
    public enum Mode { CPU, GPU };

    [Header("Generation modes")]
    public Mode meshGenerationMode;
    public Mode heightMapGenerationMode;
    public Mode noiseGenerationMode;
    [Space(10)]
    public MeshSettings meshSettings;
    public HeightMapSettings heightMapSettings;
    public ComputeShaders computeShaders;
    public TextureData textureData;
    [Space(10)]
    public NoiseSettings noiseSettings;
}