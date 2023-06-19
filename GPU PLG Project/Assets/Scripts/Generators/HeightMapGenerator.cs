using UnityEngine;

public static class HeightMapGenerator
{
    private static float[] _noise;
    private static float[] _heights;
    private static int _idx;

    public static float[] GenerateHeightMap(Settings settings, Vector2 topLeftCorner)
    {
        Settings.GenerationMode mode = settings.heightMapGenerationMode;
        if (mode == Settings.GenerationMode.CPU) return GetHeightArrayCPU(settings, topLeftCorner);
        if (mode == Settings.GenerationMode.GPU) return GetHeightArrayGPU(settings, topLeftCorner);
        else
        {
            Debug.Log("GenerateHeightMap returns null");
            return null;
        }
    }

    public static float[] GetHeightArrayCPU(Settings settings, Vector2 topLeftCorner)
    {
        _noise = NoiseGenerator.GenerateNoise(settings, topLeftCorner);

        float startTime = Time.realtimeSinceStartup;

        _heights = new float[settings.ChunkSize * settings.ChunkSize];

        for (int y = 0; y < settings.ChunkSize; y++)
        {
            for (int x = 0; x < settings.ChunkSize; x++)
            {
                _idx = x + y * settings.ChunkSize;

                _heights[_idx] = settings.heightCurve.Evaluate(_noise[_idx]) * settings.heightMultiplier;
            }
        }

        TerrainGenerator.Instance.AddTime(Time.realtimeSinceStartup - startTime, 2);

        return _heights;
    }

    public static float[] GetHeightArrayGPU(Settings settings, Vector2 topLeftCorner)
    {
        _noise = NoiseGenerator.GenerateNoise(settings, topLeftCorner);

        var startTime = Time.realtimeSinceStartup;

        _heights = new float[settings.ChunkSize * settings.ChunkSize];

        int numVertsPerLineI = settings.ChunkSize;
        float numVertsPerLineF = settings.ChunkSize;
        int numVerts = (int)Mathf.Pow(numVertsPerLineI, 2);

        ComputeShader heightmapCS = settings.HeightMapComputeShader;

        uint[] kernelThreadGroupSizes = new uint[3];
        int[] threadGroups = new int[2];

        // Kernel to execute
        int kernel = heightmapCS.FindKernel("Heightmap");

        // Set variables
        heightmapCS.SetFloat("heightmapMultiplier", settings.heightMultiplier);
        heightmapCS.SetInt("numVertsPerLine_ui", numVertsPerLineI);
        heightmapCS.SetFloat("numVertsPerLine_f", numVertsPerLineF);

        // Create buffers
        ComputeBuffer heightmapBuffer = new ComputeBuffer(numVerts, sizeof(float));
        ComputeBuffer animationKeyBuffer = new ComputeBuffer(settings.heightCurve.keys.Length, CurveKey.GetByteSize());

        // Set buffers
        heightmapBuffer.SetData(_noise);
        animationKeyBuffer.SetData(settings.heightCurve.keys.ToCurveKey());

        heightmapCS.SetBuffer(kernel, "heightmapResult", heightmapBuffer);
        heightmapCS.SetBuffer(kernel, "curveKeysBuffer", animationKeyBuffer);

        // Kernel config 
        heightmapCS.GetKernelThreadGroupSizes(kernel, out kernelThreadGroupSizes[0], out kernelThreadGroupSizes[1], out kernelThreadGroupSizes[2]);

        threadGroups[0] = Mathf.CeilToInt(numVertsPerLineF / kernelThreadGroupSizes[0]);
        threadGroups[1] = Mathf.CeilToInt(numVertsPerLineF / kernelThreadGroupSizes[1]);

        // Call kernel
        heightmapCS.Dispatch(kernel, threadGroups[0], threadGroups[1], 1);

        // Get result
        heightmapBuffer.GetData(_heights);

        // Free memory
        heightmapBuffer.Dispose();
        animationKeyBuffer.Dispose();

        TerrainGenerator.Instance.AddTime(Time.realtimeSinceStartup - startTime, 2);

        return _heights;
    }

    /// <summary>
    /// Extracts the data needed by CurveKeys from Keyframes.
    /// </summary>
    /// <param name="keyframes">Array of Keyframes where data will be obtained from.</param>
    /// <returns>An array of CurveKeys.</returns>
    private static CurveKey[] ToCurveKey(this Keyframe[] keyframes)
    {
        CurveKey[] curveKeys = new CurveKey[keyframes.Length];

        for (int i = 0; i < keyframes.Length; i++)
        {
            curveKeys[i].time = keyframes[i].time;
            curveKeys[i].value = keyframes[i].value;
            curveKeys[i].inTangent = keyframes[i].inTangent;
            curveKeys[i].outTangent = keyframes[i].outTangent;
        }

        return curveKeys;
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