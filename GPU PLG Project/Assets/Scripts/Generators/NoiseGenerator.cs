using UnityEngine;

public class NoiseGenerator : MonoBehaviour
{
    private static int _numVertsPerLine;

    private static float[] noiseValues;
    private static Vector2[] octaveOffsets;

    public static float[] GenerateNoise(Settings settings, Vector2 topLeftCorner)
    {
        Settings.Mode mode = settings.noiseGenerationMode;
        if (mode == Settings.Mode.CPU) return GenerateNoiseCPU(settings, topLeftCorner);
        // if (mode == Settings.Mode.GPU) return GenerateHeightMapGPU(settings, sampleCentre);
        else
        {
            Debug.Log("GenerateNoise returns null");
            return null;
        }
    }

    public static float[] GenerateNoiseCPU(Settings settings, Vector2 topLeftCorner)
    {
        _numVertsPerLine = settings.ChunkSize;

        noiseValues = new float[_numVertsPerLine * _numVertsPerLine];
        octaveOffsets = new Vector2[settings.octaves];

        System.Random prng = new System.Random(settings.seed);

        float maxPossibleHeight = 0;
        float amplitude = 1;
        float frequency = 1;

        for (int i = 0; i < settings.octaves; i++)
        {
            float offsetX = prng.Next(-100000, 100000) + settings.offset.x + topLeftCorner.x;
            float offsetY = prng.Next(-100000, 100000) + settings.offset.y + topLeftCorner.y;
            octaveOffsets[i] = new Vector2(offsetX, offsetY);

            maxPossibleHeight += amplitude;
            amplitude *= settings.persistance;
        }

        for (int y = 0; y < _numVertsPerLine; y++)
        {
            for (int x = 0; x < _numVertsPerLine; x++)
            {
                amplitude = 1;
                frequency = 1;
                float noiseValue = 0;

                for (int i = 0; i < settings.octaves; i++)
                {
                    float sampleX = (x + octaveOffsets[i].x) / settings.scale * frequency;
                    float sampleY = (y + octaveOffsets[i].y) / settings.scale * frequency;

                    //Value between -1 and 1
                    float perlinValue = Mathf.PerlinNoise(sampleX, sampleY) * 2 - 1;
                    noiseValue += perlinValue * amplitude;

                    amplitude *= settings.persistance;
                    frequency *= settings.lacunarity;
                }

                noiseValues[x + y * _numVertsPerLine] = noiseValue;

                float normalizedHeight = (noiseValues[x + y * _numVertsPerLine] + 1) / (maxPossibleHeight / 0.9f);
                noiseValues[x + y * _numVertsPerLine] = Mathf.Clamp(normalizedHeight, 0, int.MaxValue);
            }
        }

        return noiseValues;
    }

    // public static float[] GenerateNoiseMapGPU(Settings settings, Vector2 sampleCentre)
    // {
    //     int numVertsPerLine = settings.meshSettings.numVertsPerLine;
    //     Vector2Int mapDim = new Vector2Int(numVertsPerLine, numVertsPerLine);

    //     NoiseSettings noiseSettings = settings.heightMapSettings.noiseSettings;
    //     ComputeShader noiseCS = settings.computeShaders.noise;

    //     // Set variables
    //     System.Random prng = new System.Random(noiseSettings.seed);
    //     Vector2[] octaveOffsets = new Vector2[noiseSettings.octaves];

    //     float maxPossibleHeight = 0;
    //     float amplitude = 1;

    //     for (int i = 0; i < noiseSettings.octaves; i++)
    //     {
    //         float offsetX = prng.Next(-100000, 100000) + noiseSettings.offset.x + sampleCentre.x;
    //         float offsetY = prng.Next(-100000, 100000) - noiseSettings.offset.y - sampleCentre.y;
    //         octaveOffsets[i] = new Vector2(offsetX, offsetY);

    //         maxPossibleHeight += amplitude;
    //         amplitude *= noiseSettings.persistance;
    //     }

    //     noiseCS.SetInts("mapDim", mapDim.ToArray());
    //     noiseCS.SetInt("octaves", noiseSettings.octaves);
    //     noiseCS.SetFloat("scale", noiseSettings.scale);
    //     noiseCS.SetFloat("lacunarity", noiseSettings.lacunarity);
    //     noiseCS.SetFloat("persistance", noiseSettings.persistance);
    //     noiseCS.SetFloat("maxPossibleHeight", maxPossibleHeight);

    //     // Kernel to execute
    //     int kernel = noiseCS.FindKernel("Noise");

    //     // Create buffers
    //     ComputeBuffer octaveOffsetsBuffer;
    //     ComputeBuffer noiseBuffer;

    //     octaveOffsetsBuffer = new ComputeBuffer(noiseSettings.octaves, sizeof(float) * 2);
    //     noiseBuffer = new ComputeBuffer(mapDim.x * mapDim.y, sizeof(float));

    //     // Set buffers
    //     noiseCS.SetBuffer(kernel, "octaveOffsets", octaveOffsetsBuffer);
    //     noiseCS.SetBuffer(kernel, "noiseResult", noiseBuffer);

    //     // Kernel config 
    //     uint[] kernelThreadGroupSizes = new uint[3];
    //     noiseCS.GetKernelThreadGroupSizes(kernel, out kernelThreadGroupSizes[0], out kernelThreadGroupSizes[1], out kernelThreadGroupSizes[2]);

    //     int[] threadGroups = {Mathf.CeilToInt(mapDim.x / kernelThreadGroupSizes[0]) + 1,
    //                           Mathf.CeilToInt(mapDim.y / kernelThreadGroupSizes[1]) + 1};

    //     // Debug.Log("---------- Noise ----------");
    //     // Debug.Log($"Dimension del mapa: x = {mapDim[0]}, y = {mapDim[1]}, z = {mapDim[2]}");
    //     // Debug.Log($"Número de grupos: x = {threadGroups[0]}, y = {threadGroups[1]}, z = {threadGroups[2]}");
    //     // Debug.Log($"Total threads: {threadGroups[0] * threadGroups[1] * 8 * 8}");
    //     noiseCS.SetInts("groupDim", threadGroups);

    //     // Call kernel
    //     noiseCS.Dispatch(kernel, threadGroups[0], threadGroups[1], 1);

    //     // Get result
    //     float[] noiseMap = new float[mapDim.x * mapDim.y];
    //     noiseBuffer.GetData(noiseMap);

    //     // Free memory
    //     octaveOffsetsBuffer.Dispose();
    //     noiseBuffer.Dispose();

    //     return noiseMap;
    // }
}