using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Generates a csv with the total time, the average for each grid and the average for each chunk for the three generation steps.
/// </summary>
[Serializable]
public class GeneralBenchmarking
{
    public short GenerationTimes;
    public bool Log;
    public bool LogMesh;
    public bool LogHeight;
    public bool LogNoise;

    [Space(10)]
    [Tooltip("Folder where the CSV is saved. If empty, Application.persistentDataPath is used.")]
    public string OutputFolder;
    [Tooltip("Name of the CSV file.")]
    public string OutputFileName = "GeneralBenchmark.csv";

    [Space(10)]
    [SerializeField]
    private Settings _settings;
    [SerializeField]
    private Transform _terrainTransform;
    [SerializeField]
    private Material _terrainMaterial;

    private List<Chunk> _chunkList;
    private static float _meshTime;
    private static float _heightTime;
    private static float _noiseTime;

    private float[][] meshMatrix = new float[7][];
    private float[][] heightMatrix = new float[7][];
    private float[][] noiseMatrix = new float[7][];

    public void Benchmark()
    {
        for (int grid = 0; grid < 7; grid++)
        {
            meshMatrix[grid] = new float[8 * 3];
            heightMatrix[grid] = new float[8 * 3];
            noiseMatrix[grid] = new float[8 * 3];
        }

        _chunkList = new List<Chunk>();

        var startTime = Time.realtimeSinceStartup;
        Debug.Log(DateTime.Now.ToString());

        string folder = string.IsNullOrWhiteSpace(OutputFolder) ? Application.persistentDataPath : OutputFolder;
        Directory.CreateDirectory(folder);
        string fileName = string.IsNullOrWhiteSpace(OutputFileName) ? "GeneralBenchmark.csv" : OutputFileName;
        string filePath = Path.Combine(folder, fileName);
        Debug.Log($"Saving benchmark to {filePath}");

        if (File.Exists(filePath))
        {
            File.Delete(filePath);
            Console.WriteLine("File deleted successfully.");
        }

        float timer;

        int gridSize = _settings.GridSize;

        using (StreamWriter writer = new StreamWriter(filePath, true))
        {
            for (gridSize = 1; gridSize < 8; gridSize++)
            {
                for (int chunkSizeIdx = 0; chunkSizeIdx < 8; chunkSizeIdx++)
                {
                    _settings.ChunkSizeIndex = chunkSizeIdx;

                    _meshTime = 0;
                    _heightTime = 0;
                    _noiseTime = 0;

                    for (int i = 0; i < GenerationTimes; i++)
                    {
                        for (int y = 0; y < gridSize; y++)
                        {
                            for (int x = 0; x < gridSize; x++)
                            {
                                _chunkList.Add(
                                    new Chunk(_settings, new Vector2(x * (_settings.ChunkSize - 1), y * (_settings.ChunkSize - 1)),
                                              _terrainTransform, _terrainMaterial, TerrainGenerator.BenchmarkMode.GeneralBenchmark)
                                    );

                                _chunkList[x + y * gridSize].GenerateChunk();
                            }
                        }
                    }

                    for (int j = 0; j < _chunkList.Count; j++)
                    {
                        Chunk chunk = _chunkList[j];

                        if (chunk != null)
                        {
                            chunk.DestroyChunk();
                        }
                    }

                    _chunkList.Clear();

                    meshMatrix[gridSize - 1][chunkSizeIdx * 3] = _meshTime;
                    meshMatrix[gridSize - 1][chunkSizeIdx * 3 + 1] = _meshTime / GenerationTimes;
                    meshMatrix[gridSize - 1][chunkSizeIdx * 3 + 2] = (_meshTime / GenerationTimes) / (gridSize * gridSize);

                    heightMatrix[gridSize - 1][chunkSizeIdx * 3] = _heightTime;
                    heightMatrix[gridSize - 1][chunkSizeIdx * 3 + 1] = _heightTime / GenerationTimes;
                    heightMatrix[gridSize - 1][chunkSizeIdx * 3 + 2] = (_heightTime / GenerationTimes) / (gridSize * gridSize);

                    noiseMatrix[gridSize - 1][chunkSizeIdx * 3] = _noiseTime;
                    noiseMatrix[gridSize - 1][chunkSizeIdx * 3 + 1] = _noiseTime / GenerationTimes;
                    noiseMatrix[gridSize - 1][chunkSizeIdx * 3 + 2] = (_noiseTime / GenerationTimes) / (gridSize * gridSize);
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

        gridSize = _settings.GridSize;

        if (Log)
            Debug.Log($"Mesh {_settings.meshGenerationMode} | Height Map {_settings.heightMapGenerationMode} | Noise {_settings.noiseGenerationMode} \n" +
                      $"{Time.realtimeSinceStartup - startTime}s to create {gridSize * gridSize} chunks of {_chunkList[0]._mesh.vertexCount} vertices {GenerationTimes} times. \n" +
                      $"Average {(Time.realtimeSinceStartup - startTime) / (gridSize * gridSize)}s each one");
        if (LogMesh)
            Debug.Log($"Mesh {_settings.meshGenerationMode} \n" +
                      $"{_meshTime}s to create {gridSize * gridSize} chunks of {_chunkList[0]._mesh.vertexCount} vertices {GenerationTimes} times. \n" +
                      $"Total vertices {_chunkList[0]._mesh.vertexCount * gridSize * gridSize} \n" +
                      $"Average {_meshTime / GenerationTimes}s each grid \n" +
                      $"Average {(_meshTime / GenerationTimes) / (gridSize * gridSize)}s each chunk");
        if (LogHeight)
            Debug.Log($"Height {_settings.meshGenerationMode} \n" +
                      $"{_heightTime}s to create {gridSize * gridSize} chunks of {_chunkList[0]._mesh.vertexCount} vertices {GenerationTimes} times. \n" +
                      $"Total vertices {_chunkList[0]._mesh.vertexCount * gridSize * gridSize} \n" +
                      $"Average {_heightTime / GenerationTimes}s each grid \n" +
                      $"Average {(_heightTime / GenerationTimes) / (gridSize * gridSize)}s each chunk");
        if (LogNoise)
            Debug.Log($"Noise {_settings.meshGenerationMode} \n" +
                      $"{_noiseTime}s to create {gridSize * gridSize} chunks of {_chunkList[0]._mesh.vertexCount} vertices {GenerationTimes} times. \n" +
                      $"Total vertices {_chunkList[0]._mesh.vertexCount * gridSize * gridSize} \n" +
                      $"Average {_noiseTime / GenerationTimes}s each grid \n" +
                      $"Average {(_noiseTime / GenerationTimes) / (gridSize * gridSize)}s each chunk");
    }

    public void AddTime(float time, int mode)
    {
        switch (mode)
        {
            case 1:
                {
                    _meshTime += time;
                    break;
                }
            case 2:
                {
                    _heightTime += time;
                    break;
                }
            case 3:
                {
                    _noiseTime += time;
                    break;
                }
            default:
                break;
        }
    }
}