using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class FineBenchmarking
{
    public short GenerationTimes;
    public int GridSizeToBenchmark;

    [Space(10)]
    [Tooltip("Folder where the CSV is saved. If empty, Application.persistentDataPath is used.")]
    public string OutputFolder;
    [Tooltip("Name of the CSV file.")]
    public string OutputFileName = "FineBenchmark.csv";

    [Space(10)]
    [SerializeField]
    private Settings _settings;
    [SerializeField]
    private Transform _terrainTransform;
    [SerializeField]
    private Material _terrainMaterial;

    private List<Chunk> _chunkList;

    private int _numberOfSamples;
    private int _currentSample;

    private float[][] meshMatrix = new float[8][];
    private float[][] heightMatrix = new float[8][];
    private float[][] noiseMatrix = new float[8][];

    public void Benchmark()
    {
        _currentSample = 0;

        _numberOfSamples = GridSizeToBenchmark * GridSizeToBenchmark * GenerationTimes;

        for (int grid = 0; grid < 8; grid++)
        {
            meshMatrix[grid] = new float[_numberOfSamples];
            heightMatrix[grid] = new float[_numberOfSamples];
            noiseMatrix[grid] = new float[_numberOfSamples];
        }

        _chunkList = new List<Chunk>();

        Debug.Log(DateTime.Now.ToString());

        string folder = string.IsNullOrWhiteSpace(OutputFolder) ? Application.persistentDataPath : OutputFolder;
        Directory.CreateDirectory(folder);
        string fileName = string.IsNullOrWhiteSpace(OutputFileName) ? "FineBenchmark.csv" : OutputFileName;
        string filePath = Path.Combine(folder, fileName);
        Debug.Log($"Saving benchmark to {filePath}");

        if (File.Exists(filePath))
        {
            File.Delete(filePath);
            Console.WriteLine("File deleted successfully.");
        }

        using (StreamWriter writer = new StreamWriter(filePath, true))
        {
            int gridSize = GridSizeToBenchmark;

            for (int chunkSizeIdx = 0; chunkSizeIdx < 8; chunkSizeIdx++)
            {
                _settings.ChunkSizeIndex = chunkSizeIdx;
                _currentSample = 0;

                for (int i = 0; i < GenerationTimes; i++)
                {
                    for (int y = 0; y < gridSize; y++)
                    {
                        for (int x = 0; x < gridSize; x++)
                        {
                            _chunkList.Add(
                                new Chunk(_settings, new Vector2(x * (_settings.ChunkSize - 1), y * (_settings.ChunkSize - 1)),
                                _terrainTransform, _terrainMaterial, TerrainGenerator.BenchmarkMode.FineBenchmark)
                                );

                            _chunkList[x + y * gridSize].GenerateChunk();
                            _currentSample++;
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
            }

            writer.WriteLine($"Grid size {GridSizeToBenchmark * GridSizeToBenchmark}");
            writer.WriteLine($"Mesh {_settings.meshGenerationMode}; 1024; 4096; 9216; 16384; 25600; 36864; 50176; 65536");

            for (int i = 0; i < _numberOfSamples; i++)
            {
                writer.WriteLine($"{i};{meshMatrix[0][i]};{meshMatrix[1][i]};{meshMatrix[2][i]};{meshMatrix[3][i]};{meshMatrix[4][i]};{meshMatrix[5][i]};{meshMatrix[6][i]};{meshMatrix[7][i]}");
            }

            writer.WriteLine($"Height {_settings.heightMapGenerationMode}; 1024; 4096; 9216; 16384; 25600; 36864; 50176; 65536");

            for (int i = 0; i < _numberOfSamples; i++)
            {
                writer.WriteLine($"{i};{heightMatrix[0][i]};{heightMatrix[1][i]};{heightMatrix[2][i]};{heightMatrix[3][i]};{heightMatrix[4][i]};{heightMatrix[5][i]};{heightMatrix[6][i]};{heightMatrix[7][i]}");
            }

            writer.WriteLine($"Noise {_settings.noiseGenerationMode}; 1024; 4096; 9216; 16384; 25600; 36864; 50176; 65536");

            for (int i = 0; i < _numberOfSamples; i++)
            {
                writer.WriteLine($"{i};{noiseMatrix[0][i]};{noiseMatrix[1][i]};{noiseMatrix[2][i]};{noiseMatrix[3][i]};{noiseMatrix[4][i]};{noiseMatrix[5][i]};{noiseMatrix[6][i]};{noiseMatrix[7][i]}");
            }
        }

        Debug.Log(DateTime.Now.ToString());
    }

    public void AddTime(float time, int mode)
    {
        switch (mode)
        {
            case 1:
                {
                    meshMatrix[_settings.ChunkSizeIndex][_currentSample] = time;
                    break;
                }
            case 2:
                {
                    heightMatrix[_settings.ChunkSizeIndex][_currentSample] = time;
                    break;
                }
            case 3:
                {
                    noiseMatrix[_settings.ChunkSizeIndex][_currentSample] = time;
                    break;
                }
            default:
                break;
        }
    }
}
