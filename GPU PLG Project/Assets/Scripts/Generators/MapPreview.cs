using UnityEngine;
using System.Collections;

public class MapPreview : MonoBehaviour
{

    public Renderer textureRender;
    public MeshFilter meshFilter;
    public MeshRenderer meshRenderer;

    public enum DrawMode { NoiseMap, Mesh, FalloffMap };
    public DrawMode drawMode;

    public Settings settings;

    public Material terrainMaterial;

    [Range(0, MeshSettings.numSupportedLODs - 1)]
    public int editorPreviewLOD;
    public bool autoUpdate;

    public void DrawMapInEditor()
    {
        Guizmos.positions.Clear();
        Guizmos.colors.Clear();

        settings.textureData.ApplyToMaterial(terrainMaterial, settings);
        settings.textureData.UpdateMeshHeights(terrainMaterial, settings);
        HeightMap heightMap = HeightMapGenerator.GenerateHeightMap(settings, Vector2.zero);

        if (drawMode == DrawMode.NoiseMap)
        {
            DrawTexture(TextureGenerator.TextureFromHeightMap(heightMap));
        }
        else if (drawMode == DrawMode.Mesh)
        {
            DrawMesh(MeshGenerator.GenerateTerrainMesh(settings, heightMap.values, editorPreviewLOD));
        }
        else if (drawMode == DrawMode.FalloffMap)
        {
            DrawTexture(TextureGenerator.TextureFromHeightMap(new HeightMap(FalloffGenerator.GenerateFalloffMap(settings.meshSettings.numVertsPerLine), 0, 1)));
        }
    }

    public void DrawTexture(Texture2D texture)
    {
        textureRender.sharedMaterial.mainTexture = texture;
        textureRender.transform.localScale = new Vector3(texture.width, 1, texture.height) / 10f;

        textureRender.gameObject.SetActive(true);
        meshFilter.gameObject.SetActive(false);
    }

    public void DrawMesh(Mesh mesh)
    {
        meshFilter.sharedMesh = mesh;

        textureRender.gameObject.SetActive(false);
        meshFilter.gameObject.SetActive(true);
    }

    void OnValuesUpdated()
    {
        if (!Application.isPlaying)
        {
            DrawMapInEditor();
        }
    }

    void OnTextureValuesUpdated()
    {
        settings.textureData.ApplyToMaterial(terrainMaterial, settings);
    }

    void OnValidate()
    {
        if (settings.meshSettings != null)
        {
            settings.meshSettings.OnValuesUpdated -= OnValuesUpdated;
            settings.meshSettings.OnValuesUpdated += OnValuesUpdated;
        }
        if (settings.heightMapSettings != null)
        {
            settings.heightMapSettings.OnValuesUpdated -= OnValuesUpdated;
            settings.heightMapSettings.OnValuesUpdated += OnValuesUpdated;
        }
        if (settings.textureData != null)
        {
            settings.textureData.OnValuesUpdated -= OnTextureValuesUpdated;
            settings.textureData.OnValuesUpdated += OnTextureValuesUpdated;
        }
    }
}
