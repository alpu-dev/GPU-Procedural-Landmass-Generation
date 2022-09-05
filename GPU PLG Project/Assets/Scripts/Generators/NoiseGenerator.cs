using UnityEngine;

public static class NoiseGenerator
{
    public enum NormalizeMode { Local, Global };

    /// <summary>
    /// Generates a 2D matrix of values from Perlin Noise function with given settings
    /// </summary>
    /// <param name="mapWidth"></param>
    /// <param name="mapHeight"></param>
    /// <param name="settings"></param>
    /// <param name="sampleCentre"></param>
    /// <returns></returns>
    public static float[,] GenerateNoiseMap(Settings settings, Vector2 sampleCentre)
    {
        int mapWidth = settings.meshSettings.numVertsPerLine;
        int mapHeight = settings.meshSettings.numVertsPerLine;

        float[,] noiseMap = new float[mapWidth, mapHeight];

        System.Random prng = new System.Random(settings.noiseSettings.seed);
        Vector2[] octaveOffsets = new Vector2[settings.noiseSettings.octaves];

        float maxPossibleHeight = 0;
        float amplitude = 1;
        float frequency = 1;

        for (int i = 0; i < settings.noiseSettings.octaves; i++)
        {
            float offsetX = prng.Next(-100000, 100000) + settings.noiseSettings.offset.x + sampleCentre.x;
            float offsetY = prng.Next(-100000, 100000) - settings.noiseSettings.offset.y - sampleCentre.y;
            octaveOffsets[i] = new Vector2(offsetX, offsetY);

            maxPossibleHeight += amplitude;
            amplitude *= settings.noiseSettings.persistance;
        }

        float maxLocalNoiseHeight = float.MinValue;
        float minLocalNoiseHeight = float.MaxValue;

        float halfWidth = mapWidth / 2f;
        float halfHeight = mapHeight / 2f;


        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {

                amplitude = 1;
                frequency = 1;
                float noiseHeight = 0;

                for (int i = 0; i < settings.noiseSettings.octaves; i++)
                {
                    float sampleX = (x - halfWidth + octaveOffsets[i].x) / settings.noiseSettings.scale * frequency;
                    float sampleY = (y - halfHeight + octaveOffsets[i].y) / settings.noiseSettings.scale * frequency;

                    //Value between -1 and 1
                    float perlinValue = Mathf.PerlinNoise(sampleX, sampleY) * 2 - 1;
                    noiseHeight += perlinValue * amplitude;

                    amplitude *= settings.noiseSettings.persistance;
                    frequency *= settings.noiseSettings.lacunarity;
                }

                if (noiseHeight > maxLocalNoiseHeight)
                {
                    maxLocalNoiseHeight = noiseHeight;
                }
                if (noiseHeight < minLocalNoiseHeight)
                {
                    minLocalNoiseHeight = noiseHeight;
                }
                noiseMap[x, y] = noiseHeight;

                // If normalize mode is global, values are gonna be above 0
                if (settings.noiseSettings.normalizeMode == NormalizeMode.Global)
                {
                    float normalizedHeight = (noiseMap[x, y] + 1) / (maxPossibleHeight / 0.9f);
                    noiseMap[x, y] = Mathf.Clamp(normalizedHeight, 0, int.MaxValue);
                }
            }
        }

        if (settings.noiseSettings.normalizeMode == NormalizeMode.Local)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                for (int x = 0; x < mapWidth; x++)
                {
                    noiseMap[x, y] = Mathf.InverseLerp(minLocalNoiseHeight, maxLocalNoiseHeight, noiseMap[x, y]);
                }
            }
        }

        return noiseMap;
    }
}

[System.Serializable]
public class NoiseSettings
{
    public NoiseGenerator.NormalizeMode normalizeMode;

    public float scale = 50;

    [Range(2, 12)]
    public int octaves = 6;
    [Range(0, 1)]
    public float persistance = .6f;
    public float lacunarity = 2;

    public int seed;
    public Vector2 offset;

    public void ValidateValues()
    {
        scale = Mathf.Max(scale, 0.01f);
        octaves = Mathf.Max(octaves, 1);
        lacunarity = Mathf.Max(lacunarity, 1);
        persistance = Mathf.Clamp01(persistance);
    }
}