using System.Runtime.InteropServices;
using UnityEngine;

public class NoiseGenerator : MonoBehaviour
{
    private static int numVertsPerLine;

    private static Vector2[] octaveOffsets;

    public static float[] GenerateNoise(Settings settings, Vector2 topLeftCorner)
    {
        Settings.Mode mode = settings.noiseGenerationMode;
        if (mode == Settings.Mode.CPU) return GenerateNoiseCPU(settings, topLeftCorner);
        if (mode == Settings.Mode.GPU) return GenerateNoiseMapGPU(settings, topLeftCorner);
        else
        {
            Debug.Log("GenerateNoise returns null");
            return null;
        }
    }

    public static float[] GenerateNoiseCPU(Settings settings, Vector2 topLeftCorner)
    {
        var startTime = Time.realtimeSinceStartup;

        numVertsPerLine = settings.ChunkSize;

        float[] noiseValues = new float[numVertsPerLine * numVertsPerLine];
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

        for (int y = 0; y < numVertsPerLine; y++)
        {
            for (int x = 0; x < numVertsPerLine; x++)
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

                noiseValues[x + y * numVertsPerLine] = noiseValue;

                float normalizedHeight = (noiseValues[x + y * numVertsPerLine] + 1) / (maxPossibleHeight / 0.9f);
                noiseValues[x + y * numVertsPerLine] = Mathf.Clamp(normalizedHeight, 0, int.MaxValue);
            }
        }

        TerrainGenerator.AddTime(Time.realtimeSinceStartup - startTime, 3);

        return noiseValues;
    }

    public static float[] GenerateNoiseMapGPU(Settings settings, Vector2 topLeftCorner)
    {
        var startTime = Time.realtimeSinceStartup;

        octaveOffsets = new Vector2[settings.octaves];
        System.Random prng = new System.Random(settings.seed);

        float maxPossibleHeight = 0;
        float amplitude = 1;

        for (int i = 0; i < settings.octaves; i++)
        {
            float offsetX = prng.Next(-100000, 100000) + settings.offset.x + topLeftCorner.x;
            float offsetY = prng.Next(-100000, 100000) + settings.offset.y + topLeftCorner.y;
            octaveOffsets[i] = new Vector2(offsetX, offsetY);

            maxPossibleHeight += amplitude;
            amplitude *= settings.persistance;
        }

        numVertsPerLine = settings.ChunkSize;
        int numVerts = (int)Mathf.Pow(numVertsPerLine, 2);

        ComputeShader noiseCS = settings.NoiseComputeShader;

        uint[] kernelThreadGroupSizes = new uint[3];
        int[] threadGroups = new int[2];

        // Kernel to execute
        int noiseKernel = noiseCS.FindKernel("Noise");

        // Set variables
        noiseCS.SetInt("numVertsPerLine_ui", numVertsPerLine);

        noiseCS.SetInt("seed", settings.seed);
        noiseCS.SetInt("octaves", settings.octaves);
        noiseCS.SetFloat("scale", settings.scale);
        noiseCS.SetFloat("lacunarity", settings.lacunarity);
        noiseCS.SetFloat("persistance", settings.persistance);
        noiseCS.SetFloat("maxPossibleHeight", maxPossibleHeight);

        // Create buffers
        ComputeBuffer noiseBuffer = new ComputeBuffer(numVerts, sizeof(float));
        ComputeBuffer octavesBuffer = new ComputeBuffer(settings.octaves, Marshal.SizeOf(typeof(Vector2)));

        // Set buffers
        noiseCS.SetBuffer(noiseKernel, "noiseResult", noiseBuffer);
        noiseCS.SetBuffer(noiseKernel, "octavesBuffer", octavesBuffer);

        octavesBuffer.SetData(octaveOffsets);

        // Kernel config 
        noiseCS.GetKernelThreadGroupSizes(noiseKernel, out kernelThreadGroupSizes[0], out kernelThreadGroupSizes[1], out kernelThreadGroupSizes[2]);

        threadGroups[0] = Mathf.CeilToInt(numVertsPerLine / kernelThreadGroupSizes[0]);
        threadGroups[1] = Mathf.CeilToInt(numVertsPerLine / kernelThreadGroupSizes[1]);

        // Call kernel
        noiseCS.Dispatch(noiseKernel, threadGroups[0], threadGroups[1], 1);

        // Get result
        float[] noiseValues = new float[numVertsPerLine * numVertsPerLine];
        noiseBuffer.GetData(noiseValues);

        // Free memory
        noiseBuffer.Dispose();
        octavesBuffer.Dispose();

        TerrainGenerator.AddTime(Time.realtimeSinceStartup - startTime, 3);

        return noiseValues;
    }
}