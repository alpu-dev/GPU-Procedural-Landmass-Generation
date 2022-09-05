using UnityEngine;

[CreateAssetMenu()]
public class ComputeShaders : ScriptableObject
{
    public ComputeShader noise;
    public ComputeShader heightmap;
    public ComputeShader mesh;
}