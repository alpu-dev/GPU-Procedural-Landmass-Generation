using UnityEngine;

[CreateAssetMenu()]
public class Settings : ScriptableObject
{
    public enum Mode { CPU, GPU };

    public Mode mode;
    public NoiseSettings noiseSettings;
    [Space(10)]
    public MeshSettings meshSettings;
    public HeightMapSettings heightMapSettings;
    public ComputeShaders computeShaders;
    public TextureData textureData;
}