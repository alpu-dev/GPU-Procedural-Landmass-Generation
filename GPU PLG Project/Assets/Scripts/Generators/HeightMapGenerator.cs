using System.Collections.Generic;
using UnityEngine;

public static class HeightMapGenerator
{
    public static HeightMap GenerateHeightMap(Settings settings, Vector2 sampleCentre)
    {
        Settings.Mode mode = settings.noiseGenerationMode;
        if (mode == Settings.Mode.CPU) return GenerateHeightMapCPU(settings, sampleCentre);
        if (mode == Settings.Mode.GPU) return GenerateHeightMapGPU(settings, sampleCentre);
        else return new HeightMap(new float[1, 1], 0, 0);
    }

    public static HeightMap GenerateHeightMapCPU(Settings settings, Vector2 sampleCentre)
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

    public static HeightMap GenerateHeightMapGPU(Settings settings, Vector2 sampleCentre)
    {
        float[,] values = NoiseGenerator.GenerateNoiseMapGPU(settings, sampleCentre);

        int mapWidth = settings.meshSettings.numVertsPerLine;
        int mapHeight = settings.meshSettings.numVertsPerLine;

        ComputeShader heightmapCS = settings.computeShaders.heightmap;

        // Set variables
        heightmapCS.SetFloat("heightmapMultiplier", settings.heightMapSettings.heightMultiplier);

        // Kernel to execute
        int kernel = heightmapCS.FindKernel("Heightmap");

        // Create buffers
        ComputeBuffer heightmapBuffer = new ComputeBuffer(mapWidth * mapHeight, sizeof(float));
        ComputeBuffer animationKeyBuffer = new ComputeBuffer(settings.heightMapSettings.heightCurve.keys.Length, CurveKey.GetByteSize());

        // Set buffers
        heightmapBuffer.SetData(values);
        animationKeyBuffer.SetData(settings.heightMapSettings.heightCurve.keys.ToCurveKey());
        heightmapCS.SetBuffer(kernel, "heightmapResult", heightmapBuffer);
        heightmapCS.SetBuffer(kernel, "curveKeysBuffer", animationKeyBuffer);

        // Kernel config 
        uint[] kernelThreadGroupSizes = new uint[3];
        heightmapCS.GetKernelThreadGroupSizes(kernel, out kernelThreadGroupSizes[0], out kernelThreadGroupSizes[1], out kernelThreadGroupSizes[2]);

        int[] threadGroups = {Mathf.CeilToInt(mapWidth / kernelThreadGroupSizes[0]) + 1,
                              Mathf.CeilToInt(mapHeight / kernelThreadGroupSizes[1]) + 1};

        // Debug.Log("---------- Heightmap ----------");
        // Debug.Log($"Dimension del mapa: x = {mapDim[0]}, y = {mapDim[1]}, z = {mapDim[2]}");
        // Debug.Log($"Número de grupos: x = {threadGroups[0]}, y = {threadGroups[1]}, z = {threadGroups[2]}");
        // Debug.Log($"Total threads: {threadGroups[0] * threadGroups[1] * 8 * 8}");
        heightmapCS.SetInts("groupDim", threadGroups);

        // Call kernel
        heightmapCS.Dispatch(kernel, threadGroups[0], threadGroups[1], 1);

        // Get result
        heightmapBuffer.GetData(values);

        // Free memory
        heightmapBuffer.Dispose();
        animationKeyBuffer.Dispose();

        // for (int y = 0; y < mapHeight; y++)
        // {
        //     for (int x = 0; x < mapWidth; x++)
        //     {
        //         Debug.Log($"Pos: {x + mapWidth * y} Value: {values[x, y]}");
        //     }
        // }

        return new HeightMap(values);
    }

    /// <summary>
    /// Extracts the data needed by CurveKeys from Keyframes.
    /// </summary>
    /// <param name="keyframes">Array of Keyframes where data will be obtained from.</param>
    /// <returns>List of CurveKeys.</returns>
    private static List<CurveKey> ToCurveKey(this Keyframe[] keyframes)
    {
        List<CurveKey> curveKeys = new List<CurveKey>();
        CurveKey curveKey;

        foreach (Keyframe keyframe in keyframes)
        {
            curveKey.time = keyframe.time;
            curveKey.value = keyframe.value;
            curveKey.inTangent = keyframe.inTangent;
            curveKey.outTangent = keyframe.outTangent;
            curveKeys.Add(curveKey);
        }

        return curveKeys;
    }
}

public struct HeightMap
{
    public readonly float[,] values;
    public readonly float minValue;
    public readonly float maxValue;

    public HeightMap(float[,] values, float minValue = 0, float maxValue = 0)
    {
        this.values = values;
        this.minValue = minValue;
        this.maxValue = maxValue;
    }
}

public struct CurveKey
{
    public float time;
    public float value;
    public float inTangent;
    public float outTangent;

    public static int GetByteSize()
    {
        return sizeof(float) * 4;
    }
}