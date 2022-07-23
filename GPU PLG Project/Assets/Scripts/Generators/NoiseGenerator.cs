using UnityEngine;
using VectorTools;

public static class NoiseGenerator
{
    public enum NormalizeMode { Local, Global };

    /// <summary>
    /// Generates a 2D matrix of values from Perlin Noise function with given settings
    /// </summary>
    /// <returns></returns>
    public static float[] GenerateNoiseMap(Vector3Int mapDim, NoiseSettings noiseSettings, ComputeShaderSettings computeShaderSettings, Vector2 sampleCentre)
    {
        #region Noise kernel
        ComputeShader noiseCS = computeShaderSettings.noise;

        // Set variables
        System.Random prng = new System.Random(noiseSettings.seed);
        Vector2[] octaveOffsets = new Vector2[noiseSettings.octaves];

        float maxPossibleHeight = 0;
        float amplitude = 1;

        for (int i = 0; i < noiseSettings.octaves; i++)
        {
            float offsetX = prng.Next(-100000, 100000) + noiseSettings.offset.x + sampleCentre.x;
            float offsetY = prng.Next(-100000, 100000) - noiseSettings.offset.y - sampleCentre.y;
            octaveOffsets[i] = new Vector2(offsetX, offsetY);

            maxPossibleHeight += amplitude;
            amplitude *= noiseSettings.persistance;
        }

        noiseCS.SetInts("mapDim", mapDim.ToArray());
        noiseCS.SetInt("octaves", noiseSettings.octaves);
        noiseCS.SetFloat("scale", noiseSettings.scale);
        noiseCS.SetFloat("lacunarity", noiseSettings.lacunarity);
        noiseCS.SetFloat("persistance", noiseSettings.persistance);
        noiseCS.SetFloat("maxPossibleHeight", maxPossibleHeight);

        // Kernel to execute
        int kernel = noiseCS.FindKernel("NoiseCS");

        // Create buffers
        ComputeBuffer octaveOffsetsBuffer;
        ComputeBuffer noiseBuffer;

        octaveOffsetsBuffer = new ComputeBuffer(noiseSettings.octaves, sizeof(float) * 2);
        noiseBuffer = new ComputeBuffer(mapDim.x * mapDim.y, sizeof(float));

        // Set buffers
        noiseCS.SetBuffer(kernel, "octaveOffsets", octaveOffsetsBuffer);
        noiseCS.SetBuffer(kernel, "noiseResult", noiseBuffer);

        // Kernel config 
        uint[] kernelThreadGroupSizes = new uint[3];
        noiseCS.GetKernelThreadGroupSizes(kernel, out kernelThreadGroupSizes[0], out kernelThreadGroupSizes[1], out kernelThreadGroupSizes[2]);

        int[] threadGroups = {Mathf.CeilToInt(mapDim.x / kernelThreadGroupSizes[0]) + 1,
                              Mathf.CeilToInt(mapDim.y / kernelThreadGroupSizes[1]) + 1,
                              Mathf.CeilToInt(mapDim.z / kernelThreadGroupSizes[2]) + 1};

        Debug.Log($"Dimension del mapa: x = {mapDim[0]}, y = {mapDim[1]}, z = {mapDim[2]}");
        Debug.Log($"Número de grupos: x = {threadGroups[0]}, y = {threadGroups[1]}, z = {threadGroups[2]}");
        Debug.Log($"Total threads: {threadGroups[0] * threadGroups[1] * 8 * 8}");
        noiseCS.SetInts("groupDim", threadGroups);

        // Call kernel
        noiseCS.Dispatch(kernel, threadGroups[0], threadGroups[1], 1);

        // Get result
        float[] noiseMap = new float[mapDim.x * mapDim.y];
        noiseBuffer.GetData(noiseMap);

        for (int i = 0; i < noiseMap.Length; i++)
        {
            Debug.Log($"Pos: {i} Value: {noiseMap[i]}");
        }

        // Free memory
        octaveOffsetsBuffer.Dispose();
        noiseBuffer.Dispose();

        #endregion

        /*
		float[] noiseMap = new float[mapWidth * mapHeight];

		System.Random prng = new System.Random (noiseSettings.seed);
		Vector2[] octaveOffsets = new Vector2[noiseSettings.octaves];

		float maxPossibleHeight = 0;
		float amplitude = 1;
		float frequency = 1;

		for (int i = 0; i < noiseSettings.octaves; i++) {
			float offsetX = prng.Next (-100000, 100000) + noiseSettings.offset.x + sampleCentre.x;
			float offsetY = prng.Next (-100000, 100000) - noiseSettings.offset.y - sampleCentre.y;
			octaveOffsets [i] = new Vector2 (offsetX, offsetY);

			maxPossibleHeight += amplitude;
			amplitude *= noiseSettings.persistance;
		}

		float maxLocalNoiseHeight = float.MinValue;
		float minLocalNoiseHeight = float.MaxValue;

		float halfWidth  = mapWidth  / 2f;
		float halfHeight = mapHeight / 2f;


		for (int y = 0; y < mapHeight; y++) {
			for (int x = 0; x < mapWidth; x++) {

				amplitude = 1;
				frequency = 1;
				float noiseHeight = 0;

				for (int i = 0; i < noiseSettings.octaves; i++) {
					float sampleX = (x - halfWidth  + octaveOffsets[i].x) / noiseSettings.scale * frequency;
					float sampleY = (y - halfHeight + octaveOffsets[i].y) / noiseSettings.scale * frequency;

					//Value between -1 and 1
					float perlinValue = Mathf.PerlinNoise(sampleX, sampleY) * 2 - 1;
					noiseHeight += perlinValue * amplitude;

					amplitude *= noiseSettings.persistance;
					frequency *= noiseSettings.lacunarity;
				}

				if (noiseHeight > maxLocalNoiseHeight) {
					maxLocalNoiseHeight = noiseHeight;
				}
				if (noiseHeight < minLocalNoiseHeight) {
					minLocalNoiseHeight = noiseHeight;
				}
				noiseMap[y * mapWidth + x] = noiseHeight;

				// If normalize mode is global, values are gonna be above 0
				if (noiseSettings.normalizeMode == NormalizeMode.Global) {
					float normalizedHeight = (noiseMap[x + y * mapWidth] + 1) / (maxPossibleHeight / 0.9f);
					noiseMap[y * mapWidth + x] = Mathf.Clamp(normalizedHeight, 0, int.MaxValue);
				}
			}
		}

		if (noiseSettings.normalizeMode == NormalizeMode.Local) {
			for (int y = 0; y < mapHeight; y++) {
				for (int x = 0; x < mapWidth; x++) {
					noiseMap[y * mapWidth + x] = Mathf.InverseLerp(minLocalNoiseHeight, maxLocalNoiseHeight, noiseMap[y * mapWidth + x]);
				}
			}
		}*/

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