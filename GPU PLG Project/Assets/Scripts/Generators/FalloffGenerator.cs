using UnityEngine;
using System.Collections;

/// <summary>
/// Static class that generates a falloff map 
/// </summary>
public static class FalloffGenerator
{

    /// <summary>
    /// Generate a bidimensinal matrix to create a falloff map
    /// </summary>
    /// <param name="size">Size of the map</param>
    /// <returns>Filled bidimensional matrix of size * size</returns>
    public static float[] GenerateFalloffMap(int size)
    {
        float[] map = new float[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float _x = x / (float)size * 2 - 1;
                float _y = y / (float)size * 2 - 1;

                float value = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
                map[x + y * size] = Evaluate(value);
            }
        }

        return map;
    }

    /// <summary>
    /// Applies a formula with two parameter to a coordinate value. 
    /// Parameter 'a' is the threshold between black and white and parameter 'b' the offset of the threshold from the center of the map
    /// </summary>
    /// <param name="value">Value of falloff map coordinate</param>
    /// <returns>Value of the formula applied to the coordinate</returns>
    static float Evaluate(float value)
    {
        float a = 3;
        float b = 2.2f;

        return Mathf.Pow(value, a) / (Mathf.Pow(value, a) + Mathf.Pow(b - b * value, a));
    }
}