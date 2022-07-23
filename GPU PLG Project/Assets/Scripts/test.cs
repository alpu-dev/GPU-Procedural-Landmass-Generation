using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class test : MonoBehaviour
{
    [SerializeField]
    public NoiseSettings noiseSettings;

    void Start()
    {
        float perlinValue;
        Unity_GradientNoise_float(new Vector2(25.2f, 0.264f), noiseSettings.scale, out perlinValue);
        for (int y = 0; y < 100; y += 25)
        {
            for (int x = 0; x < 100; x += 25)
            {

                Debug.Log(perlinValue);
            }
        }
    }

    Vector2 unity_gradientNoise_dir(Vector2 p)
    {
        p = reminder(p, 289);
        float x = (34 * p.x + 1) * p.x % 289 + p.y;
        x = (34 * x + 1) * x % 289;
        x = frac(x / 41) * 2 - 1;
        return new Vector2(x - Mathf.Floor(x + 0.5f), Mathf.Abs(x) - 0.5f).normalized;
    }

    float unity_gradientNoise(Vector2 p)
    {
        Vector2 ip = floor(p);
        Vector2 fp = frac(p);
        float d00 = Vector2.Dot(unity_gradientNoise_dir(ip), fp);
        Debug.Log("d00 " + d00);
        float d01 = Vector2.Dot(unity_gradientNoise_dir(ip + new Vector2(0, 1)), fp - new Vector2(0, 1));
        Debug.Log("d01 " + d01);
        float d10 = Vector2.Dot(unity_gradientNoise_dir(ip + new Vector2(1, 0)), fp - new Vector2(1, 0));
        Debug.Log("d10 " + d10);
        float d11 = Vector2.Dot(unity_gradientNoise_dir(ip + new Vector2(1, 1)), fp - new Vector2(1, 1));
        Debug.Log("d11 " + d11);
        fp = fp * fp * fp * (fp * new Vector2((fp.x * 6 - 15) + 10, (fp.y * 6 - 15) + 10));
        Debug.Log("fp " + fp);
        return lerp(lerp(d00, d01, fp.y), lerp(d10, d11, fp.y), fp.x);
    }

    void Unity_GradientNoise_float(Vector2 UV, float Scale, out float Out)
    {
        Out = unity_gradientNoise(UV * Scale) + 0.5f;
    }

    private Vector2 reminder(Vector2 v, int x)
    {
        return new Vector2(v.x % x, v.y % x);
    }

    private float frac(float x)
    {
        return x - Mathf.Floor(x);
    }
    private Vector2 frac(Vector2 v)
    {
        return new Vector2(v.x - Mathf.Floor(v.x), v.y - Mathf.Floor(v.y));
    }
    private Vector2 floor(Vector2 v)
    {
        return new Vector2(Mathf.Floor(v.x), Mathf.Floor(v.y));
    }
    private float lerp(float a, float b, float t)
    {
        return a + (b - a) * t;
    }
}
