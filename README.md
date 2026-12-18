# GPU Procedural Landmass Generation

Procedural terrain generation in Unity where every stage of the pipeline (noise, height map and mesh) can run on the **CPU** or on the **GPU** through compute shaders. The project also includes a benchmarking system to compare both approaches across different chunk and grid sizes.

Based on Sebastian Lague's [Procedural Landmass Generation](https://github.com/SebLague/Procedural-Landmass-Generation), with the generation pipeline rewritten to run on the GPU.

## Features

- **Hybrid CPU/GPU pipeline**: each stage can be switched independently between CPU and GPU from the `Settings` asset.
- **Perlin noise with octaves** (scale, octaves, persistence, lacunarity, seed and offset), implemented in HLSL for the GPU path.
- **Height curve evaluated on the GPU**: the `AnimationCurve` keyframes are sent to the compute shader as a buffer and evaluated there.
- **GPU mesh building**: vertices, triangles, UVs and normals are computed in a compute shader.
- **Chunk-based terrain**: an N×N grid of chunks, with chunk sizes from 32 to 256 vertices per side.
- **Height-based texturing**: a custom shader blends texture layers (water, sand, grass, rock, snow…) with tint, blend strength and scale per layer.
- **Benchmarking**: measures the time of each stage and exports the results to CSV.

## Pipeline

```
Noise  ──►  Height map  ──►  Mesh  ──►  Chunk (MeshRenderer)
(Noise.compute)  (Heightmap.compute)  (Mesh.compute)
```

| Stage | CPU | GPU | Description |
|---|---|---|---|
| Noise | `NoiseGenerator.GenerateNoiseCPU` | `Noise.compute` | Normalized multi-octave Perlin noise |
| Height map | `HeightMapGenerator.GetHeightArrayCPU` | `Heightmap.compute` | Applies the height curve and multiplier |
| Mesh | `MeshGenerator.GenerateMeshCPU` | `Mesh.compute` | Vertices, triangles, UVs and normals |

## Requirements

- **Unity 2021.3.13f1** (or a compatible 2021.3 LTS version)
- A GPU with compute shader support (DirectX 11+, Vulkan, Metal)

## Getting started

1. Clone the repository:
   ```bash
   git clone https://github.com/alpu-dev/GPU-Procedural-Landmass-Generation.git
   ```
2. Open the `GPU PLG Project` folder with Unity Hub.
3. Open `Assets/Scenes/SampleScene.unity`.
4. Select the object with the `TerrainGenerator` component and click **Generate** in the Inspector, or press Play.

## Configuration

Parameters live in `Assets/ScriptableObjects/Settings.asset`:

| Group | Parameters |
|---|---|
| Generation modes | `Mesh`, `Height Map`, `Noise` → `CPU` / `GPU` |
| Mesh | `GridSize` (chunks per side), `ChunkSizeIndex` (32, 64, 96 … 256 vertices) |
| Height map | `heightCurve`, `heightMultiplier` |
| Noise | `scale`, `octaves` (2–12), `persistance`, `lacunarity`, `seed`, `offset` |
| Shaders | References to the three compute shaders and the `TextureData` asset |

Texture layers are configured in `Assets/ScriptableObjects/Texture Data.asset`.

## Benchmarking

Two modes, enabled from the `TerrainGenerator` component:

- **General Benchmark**: generates grids from 1×1 to 7×7 for all 8 chunk sizes and records total time, average per grid and average per chunk for each stage.
- **Fine Benchmark**: for a fixed grid size, records the time of every individual chunk for each of the 8 chunk sizes.

Results are written as semicolon-separated CSV files. The output location is set in the Inspector, under each benchmark section of the `TerrainGenerator` component:

| Field | Description | Default |
|---|---|---|
| `Output Folder` | Folder where the CSV is saved (created if it doesn't exist) | Empty → [`Application.persistentDataPath`](https://docs.unity3d.com/ScriptReference/Application-persistentDataPath.html) |
| `Output File Name` | Name of the CSV file | `GeneralBenchmark.csv` / `FineBenchmark.csv` |

The full path is printed to the Console when a benchmark starts. An existing file with the same name is overwritten.

## Project structure

```
GPU PLG Project/Assets/
├── Scenes/              SampleScene
├── ScriptableObjects/   Settings and Texture Data
├── Material/            Terrain materials
├── Textures/            Texture layers
└── Scripts/
    ├── Generators/      TerrainGenerator, NoiseGenerator, HeightMapGenerator, MeshGenerator
    ├── Shaders/         Noise / Heightmap / Mesh compute shaders and Terrain.shader
    ├── Benchmarking/    GeneralBenchmarking, FineBenchmarking
    ├── Data/            Settings, TextureData, UpdatableData
    ├── Editor/          Custom inspector with the "Generate" button
    ├── Chunk.cs
    └── Tools.cs
```

## Credits

- Original project and base concepts: [Sebastian Lague – Procedural Landmass Generation](https://github.com/SebLague/Procedural-Landmass-Generation)
- GPU implementation and benchmarking: Alpudev

## License

Distributed under the MIT License. See [`LICENSE`](LICENSE).
