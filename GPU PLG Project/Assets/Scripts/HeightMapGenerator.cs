using UnityEngine;

public static class HeightMapGenerator {
	/// <summary>
	/// 
	/// </summary>
	/// <param name="width"></param>
	/// <param name="height"></param>
	/// <param name="noiseSettings"></param>
	/// <param name="sampleCentre"></param>
	/// <returns></returns>
	public static HeightMap GenerateHeightMap(int width, int height, HeightMapSettings noiseSettings, ComputeShaderSettings computeShaderSettings, Vector2 sampleCentre) 
	{
		float[] values = Noise.GenerateNoiseMap(width, height, noiseSettings.noiseSettings, computeShaderSettings, sampleCentre);

		AnimationCurve heightCurve_threadsafe = new AnimationCurve (noiseSettings.heightCurve.keys);

		float minValue = float.MaxValue;
		float maxValue = float.MinValue;

		for (int i = 0; i < width; i++) 
		{
			for (int j = 0; j < height; j++) 
			{
				int id = j * width + i;

				values[id] *= heightCurve_threadsafe.Evaluate(values[id]) * noiseSettings.heightMultiplier;

				maxValue = Mathf.Max(maxValue, values[id]);
				minValue = Mathf.Min(minValue, values[id]);
			}
		}

		return new HeightMap(values, minValue, maxValue);
	}
}

public struct HeightMap 
{
	public readonly float[] values;
	public readonly float minValue;
	public readonly float maxValue;

	public HeightMap(float[] values, float minValue, float maxValue)
	{
		this.values   = values;
		this.minValue = minValue;
		this.maxValue = maxValue;
	}
}