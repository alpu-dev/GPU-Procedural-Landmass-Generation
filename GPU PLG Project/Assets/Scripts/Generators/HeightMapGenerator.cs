using UnityEngine;

public static class HeightMapGenerator
{
    /// <summary>
    /// 
    /// </summary>
    /// <param name="width"></param>
    /// <param name="height"></param>
    /// <param name="settings"></param>
    /// <param name="sampleCentre"></param>
    /// <returns></returns>
    public static HeightMap GenerateHeightMap(Settings settings, Vector2 sampleCentre)
    {
        float[,] values = NoiseGenerator.GenerateNoiseMap(settings, sampleCentre);

        AnimationCurve heightCurve_threadsafe = new AnimationCurve(settings.heightMapSettings.heightCurve.keys);

        float minValue = float.MaxValue;
        float maxValue = float.MinValue;

        for (int i = 0; i < settings.meshSettings.numVertsPerLine; i++)
        {
            for (int j = 0; j < settings.meshSettings.numVertsPerLine; j++)
            {
                values[i, j] *= heightCurve_threadsafe.Evaluate(values[i, j]) * settings.heightMapSettings.heightMultiplier;

                if (values[i, j] > maxValue)
                {
                    maxValue = values[i, j];
                }
                if (values[i, j] < minValue)
                {
                    minValue = values[i, j];
                }
            }
        }

        return new HeightMap(values, minValue, maxValue);
    }
}

public struct HeightMap
{
    public readonly float[,] values;
    public readonly float minValue;
    public readonly float maxValue;

    public HeightMap(float[,] values, float minValue, float maxValue)
    {
        this.values = values;
        this.minValue = minValue;
        this.maxValue = maxValue;
    }
}