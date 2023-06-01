using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class TerrainGenerator : MonoBehaviour
{
    public int GridSize;

    [SerializeField]
    private Settings _settings;
    private Renderer _textureRender;
    private MeshFilter _meshFilter;
    public Material terrainMaterial;

    [Header("Benchmark")]
    public short generationTimes;
    public bool Log;
    public bool LogMesh;
    public bool LogHeight;
    public bool LogNoise;

    private List<Chunk> _chunkList;
    private static float _meshTime;
    private static float _heightTime;
    private static float _noiseTime;
    private static float _totalmeshTime;
    private static float _totalheightTime;
    private static float _totalnoiseTime;

    float[][] meshMatrix = new float[7][];
    float[][] heightMatrix = new float[7][];
    float[][] noiseMatrix = new float[7][];

    private void Start()
    {
        GenerateTerrain();
    }

    public void GenerateTerrain()
    {
        for (int grid = 0; grid < 7; grid++)
        {
            meshMatrix[grid] = new float[8 * 3];
            heightMatrix[grid] = new float[8 * 3];
            noiseMatrix[grid] = new float[8 * 3];
        }

        _settings.textureData.ApplyToMaterial(terrainMaterial, _settings);
        _settings.textureData.UpdateMeshHeights(terrainMaterial, _settings);

        while (transform.childCount > 0) GameObject.DestroyImmediate(transform.GetChild(0).gameObject);

        _chunkList = new List<Chunk>();

        var startTime = Time.realtimeSinceStartup;
        Debug.Log(DateTime.Now.ToString());

        string filePath = "data.csv";

        if (File.Exists(filePath))
        {
            File.Delete(filePath);
            Console.WriteLine("File deleted successfully.");
        }

        float timer;

        using (StreamWriter writer = new StreamWriter(filePath, true))
        {
            for (int gridSize = 1; gridSize < 8; gridSize++)
            {
                //Debug.Log($"---------------------- Grid {grid * grid} ---------------------------");

                GridSize = gridSize;

                for (int chunkSizeIdx = 0; chunkSizeIdx < 8; chunkSizeIdx++)
                {
                    //Debug.Log($"|      Chunk {chunk}       |");

                    _settings.ChunkSizeIndex = chunkSizeIdx;

                    _meshTime = 0;
                    _heightTime = 0;
                    _noiseTime = 0;

                    for (int i = 0; i < generationTimes; i++)
                    {
                        for (int y = 0; y < GridSize; y++)
                            for (int x = 0; x < GridSize; x++)
                            {
                                _chunkList.Add(new Chunk(_settings, new Vector2(x * (_settings.ChunkSize - 1), y * (_settings.ChunkSize - 1)), transform, terrainMaterial));
                                _chunkList[x + y * GridSize].GenerateChunk();
                            }
                    }

                    foreach (var chunk in _chunkList)
                        if (chunk != null) chunk.DestroyChunk();

                    _chunkList.Clear();

                    //Debug.Log("_meshTime " + _meshTime);
                    //Debug.Log("_heightTime " + _heightTime);
                    //Debug.Log("_noiseTime " + _noiseTime);
                    //Debug.Log("------------------------");

                    meshMatrix[gridSize - 1][chunkSizeIdx * 3] = _meshTime;
                    meshMatrix[gridSize - 1][chunkSizeIdx * 3 + 1] = _meshTime / generationTimes;
                    meshMatrix[gridSize - 1][chunkSizeIdx * 3 + 2] = (_meshTime / generationTimes) / (GridSize * GridSize);

                    heightMatrix[gridSize - 1][chunkSizeIdx * 3] = _heightTime;
                    heightMatrix[gridSize - 1][chunkSizeIdx * 3 + 1] = _heightTime / generationTimes;
                    heightMatrix[gridSize - 1][chunkSizeIdx * 3 + 2] = (_heightTime / generationTimes) / (GridSize * GridSize);

                    noiseMatrix[gridSize - 1][chunkSizeIdx * 3] = _noiseTime;
                    noiseMatrix[gridSize - 1][chunkSizeIdx * 3 + 1] = _noiseTime / generationTimes;
                    noiseMatrix[gridSize - 1][chunkSizeIdx * 3 + 2] = (_noiseTime / generationTimes) / (GridSize * GridSize);
                }
            }

            timer = Time.realtimeSinceStartup - startTime;

            writer.WriteLine($"Mesh {_settings.meshGenerationMode}; 1; 4; 9; 16; 25; 36; 49");
            for (int i = 0; i < 8; i++)
            {
                int chunkSize = Settings.SupportedChunkSizes[i];
                writer.WriteLine($"{chunkSize * chunkSize};{meshMatrix[0][i * 3]};{meshMatrix[1][i * 3]};{meshMatrix[2][i * 3]};{meshMatrix[3][i * 3]};{meshMatrix[4][i * 3]};{meshMatrix[5][i * 3]};{meshMatrix[6][i * 3]}");
                writer.WriteLine($"{chunkSize * chunkSize};{meshMatrix[0][i * 3 + 1]};{meshMatrix[1][i * 3 + 1]};{meshMatrix[2][i * 3 + 1]};{meshMatrix[3][i * 3 + 1]};{meshMatrix[4][i * 3 + 1]};{meshMatrix[5][i * 3 + 1]};{meshMatrix[6][i * 3 + 1]}");
                writer.WriteLine($"{chunkSize * chunkSize};{meshMatrix[0][i * 3 + 2]};{meshMatrix[1][i * 3 + 2]};{meshMatrix[2][i * 3 + 2]};{meshMatrix[3][i * 3 + 2]};{meshMatrix[4][i * 3 + 2]};{meshMatrix[5][i * 3 + 2]};{meshMatrix[6][i * 3 + 2]}");
            }
            writer.WriteLine($"Height {_settings.heightMapGenerationMode}; 1; 4; 9; 16; 25; 36; 49");
            for (int i = 0; i < 8; i++)
            {
                int chunkSize = Settings.SupportedChunkSizes[i];
                writer.WriteLine($"{chunkSize * chunkSize};{heightMatrix[0][i * 3]};{heightMatrix[1][i * 3]};{heightMatrix[2][i * 3]};{heightMatrix[3][i * 3]};{heightMatrix[4][i * 3]};{heightMatrix[5][i * 3]};{heightMatrix[6][i * 3]}");
                writer.WriteLine($"{chunkSize * chunkSize};{heightMatrix[0][i * 3 + 1]};{heightMatrix[1][i * 3 + 1]};{heightMatrix[2][i * 3 + 1]};{heightMatrix[3][i * 3 + 1]};{heightMatrix[4][i * 3 + 1]};{heightMatrix[5][i * 3 + 1]};{heightMatrix[6][i * 3 + 1]}");
                writer.WriteLine($"{chunkSize * chunkSize};{heightMatrix[0][i * 3 + 2]};{heightMatrix[1][i * 3 + 2]};{heightMatrix[2][i * 3 + 2]};{heightMatrix[3][i * 3 + 2]};{heightMatrix[4][i * 3 + 2]};{heightMatrix[5][i * 3 + 2]};{heightMatrix[6][i * 3 + 2]}");
            }
            writer.WriteLine($"Noise {_settings.noiseGenerationMode}; 1; 4; 9; 16; 25; 36; 49");
            for (int i = 0; i < 8; i++)
            {
                int chunkSize = Settings.SupportedChunkSizes[i];
                writer.WriteLine($"{chunkSize * chunkSize};{noiseMatrix[0][i * 3]};{noiseMatrix[1][i * 3]};{noiseMatrix[2][i * 3]};{noiseMatrix[3][i * 3]};{noiseMatrix[4][i * 3]};{noiseMatrix[5][i * 3]};{noiseMatrix[6][i * 3]}");
                writer.WriteLine($"{chunkSize * chunkSize};{noiseMatrix[0][i * 3 + 1]};{noiseMatrix[1][i * 3 + 1]};{noiseMatrix[2][i * 3 + 1]};{noiseMatrix[3][i * 3 + 1]};{noiseMatrix[4][i * 3 + 1]};{noiseMatrix[5][i * 3 + 1]};{noiseMatrix[6][i * 3 + 1]}");
                writer.WriteLine($"{chunkSize * chunkSize};{noiseMatrix[0][i * 3 + 2]};{noiseMatrix[1][i * 3 + 2]};{noiseMatrix[2][i * 3 + 2]};{noiseMatrix[3][i * 3 + 2]};{noiseMatrix[4][i * 3 + 2]};{noiseMatrix[5][i * 3 + 2]};{noiseMatrix[6][i * 3 + 2]}");
            }
        }

        Debug.Log(DateTime.Now.ToString());

        if (Log)
            Debug.Log($"Suma {_totalmeshTime + _totalheightTime + _totalnoiseTime}s \n" +
                      $"Real {timer}s");
        if (LogMesh)
            Debug.Log($"Mesh {_settings.meshGenerationMode} \n" +
                      $"{_totalmeshTime}s");
        if (LogHeight)
            Debug.Log($"Height {_settings.heightMapGenerationMode} \n" +
                      $"{_totalheightTime}s");
        if (LogNoise)
            Debug.Log($"Noise {_settings.noiseGenerationMode} \n" +
                      $"{_totalnoiseTime}s");

        /*for (int i = 0; i < generationTimes; i++)
        {
            for (int y = 0; y < GridSize; y++)
                for (int x = 0; x < GridSize; x++)
                {
                    _chunkList.Add(new Chunk(_settings, new Vector2(x * (size - 1), y * (size - 1)), transform, terrainMaterial));
                    _chunkList[x + y * GridSize].GenerateChunk();
                }
        }*/

        /*if (Log)
            Debug.Log($"Mesh {_settings.meshGenerationMode} | Height Map {_settings.heightMapGenerationMode} | Noise {_settings.noiseGenerationMode} \n" +
                      $"{Time.realtimeSinceStartup - startTime}s to create {GridSize * GridSize} chunks of {_chunkList[0]._mesh.vertexCount} vertices {generationTimes} times. \n" +
                      $"Average {(Time.realtimeSinceStartup - startTime) / (GridSize * GridSize)}s each one");
        if (LogMesh)
            Debug.Log($"Mesh {_settings.meshGenerationMode} \n" +
                      $"{_meshTime}s to create {GridSize * GridSize} chunks of {_chunkList[0]._mesh.vertexCount} vertices {generationTimes} times. \n" +
                      $"Total vertices {_chunkList[0]._mesh.vertexCount * GridSize * GridSize} \n" +
                      $"Average {_meshTime / generationTimes}s each grid \n" +
                      $"Average {(_meshTime / generationTimes) / (GridSize * GridSize)}s each chunk");
        if (LogHeight)
            Debug.Log($"Height {_settings.meshGenerationMode} \n" +
                      $"{_heightTime}s to create {GridSize * GridSize} chunks of {_chunkList[0]._mesh.vertexCount} vertices {generationTimes} times. \n" +
                      $"Total vertices {_chunkList[0]._mesh.vertexCount * GridSize * GridSize} \n" +
                      $"Average {_heightTime / generationTimes}s each grid \n" +
                      $"Average {(_heightTime / generationTimes) / (GridSize * GridSize)}s each chunk");
        if (LogNoise)
            Debug.Log($"Noise {_settings.meshGenerationMode} \n" +
                      $"{_noiseTime}s to create {GridSize * GridSize} chunks of {_chunkList[0]._mesh.vertexCount} vertices {generationTimes} times. \n" +
                      $"Total vertices {_chunkList[0]._mesh.vertexCount * GridSize * GridSize} \n" +
                      $"Average {_noiseTime / generationTimes}s each grid \n" +
                      $"Average {(_noiseTime / generationTimes) / (GridSize * GridSize)}s each chunk");*/
    }

    public static void AddTime(float time, int mode)
    {
        switch (mode)
        {
            case 1:
                _meshTime += time;
                _totalmeshTime += time;
                break;
            case 2:
                _heightTime += time;
                _totalheightTime += time;
                break;
            case 3:
                _noiseTime += time;
                _totalnoiseTime += time;
                break;
            default: break;
        }
    }

    //private void OnDrawGizmos()
    //{
    //    for (int i = 30000; i < _chunkList[0]._mesh.vertexCount - 5000; i++)
    //    {
    //        // Gizmos.DrawSphere(vertex, 0.1f);
    //        UnityEditor.Handles.Label(_chunkList[0]._mesh.vertices[i], $"{i}");
    //    }
    //}

    //private void OnDrawGizmos()
    //{
    //    for (int i = 1000; i < 3000; i++)
    //    {
    //        // Gizmos.DrawSphere(vertex, 0.1f);
    //        Handles.Label(_chunkList[0]._mesh.vertices[i], $"{i}");
    //    }
    //}

    public void DrawTexture(Texture2D texture)
    {
        _textureRender.sharedMaterial.mainTexture = texture;
        _textureRender.transform.localScale = new Vector3(texture.width, 1, texture.height) / 10f;

        _textureRender.gameObject.SetActive(true);
        _meshFilter.gameObject.SetActive(false);
    }
}