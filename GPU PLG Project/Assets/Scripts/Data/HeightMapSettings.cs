using UnityEngine;

/// <summary>
/// Class containing height map settings
/// </summary>
[CreateAssetMenu()]
public class HeightMapSettings : UpdatableData
{

    public NoiseSettings noiseSettings;

    public AnimationCurve heightCurve;
    public float heightMultiplier;

    public bool useFalloff;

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

    protected override void OnValidate()
    {
        noiseSettings.ValidateValues();
        base.OnValidate();
    }

#endif
}
