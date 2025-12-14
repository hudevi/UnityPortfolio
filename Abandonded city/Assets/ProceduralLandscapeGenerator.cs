using UnityEngine;

[RequireComponent(typeof(Terrain))]
public class ProceduralLandscapeGenerator : MonoBehaviour
{
    public enum NoiseType { Perlin, Billow, Ridged }

    [System.Serializable]
    public class TerrainLayerSettings
    {
        public TerrainLayer layer;
        [Range(0, 1)]
        public float startHeight;
    }

    [Header("Noise Settings")]
    public NoiseType noiseType = NoiseType.Perlin;
    public float scale = 20f;
    public float offsetX = 100f;
    public float offsetY = 100f;
    public int octaves = 4;
    public float lacunarity = 2f;
    [Range(0,1)]
    public float persistence = 0.5f;

    [Header("Texturing")]
    public TerrainLayerSettings[] terrainLayers;

    [Header("Generation Settings")]
    public bool autoUpdate = true;


    private Terrain terrain;

    void Awake()
    {
        terrain = GetComponent<Terrain>();
    }

    void Start()
    {
        GenerateTerrain();
    }

    // This will be called whenever a value is changed in the inspector
    void OnValidate()
    {
        if (autoUpdate)
        {
            if (terrain == null)
            {
                terrain = GetComponent<Terrain>();
            }
            GenerateTerrain();
        }
    }

    public void GenerateTerrain()
    {
        if (terrain.terrainData == null)
        {
            terrain.terrainData = new TerrainData();
            return; // Wait for terrain data to be initialized
        }

        // Read dimensions directly from the terrain data
        int heightmapWidth = terrain.terrainData.heightmapResolution;
        int heightmapHeight = terrain.terrainData.heightmapResolution;

        float[,] heights = GenerateHeights(heightmapWidth, heightmapHeight);
        terrain.terrainData.SetHeights(0, 0, heights);

        if (terrainLayers != null && terrainLayers.Length > 0)
        {
            terrain.terrainData.terrainLayers = GetTerrainLayers();
            terrain.terrainData.SetAlphamaps(0, 0, GenerateSplatmap(heights));
        }
    }

    float[,] GenerateHeights(int width, int height)
    {
        float[,] heights = new float[height, width];
        
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                heights[y, x] = CalculateHeight(x, y, width, height);
            }
        }
        return heights;
    }

    float CalculateHeight(int x, int y, int width, int height)
    {
        float amplitude = 1;
        float frequency = 1;
        float noiseHeight = 0;

        for (int i = 0; i < octaves; i++)
        {
            float xCoord = (float)x / width * scale * frequency + offsetX;
            float yCoord = (float)y / height * scale * frequency + offsetY;

            // Base Perlin sample
            float sample = Mathf.PerlinNoise(xCoord, yCoord);
            float noiseValue;

            // Apply selected noise type logic
            switch (noiseType)
            {
                default:
                case NoiseType.Perlin:
                    noiseValue = sample;
                    break;
                case NoiseType.Billow:
                    // Creates rolling hills by taking the absolute value
                    noiseValue = Mathf.Abs(sample * 2f - 1f);
                    break;
                case NoiseType.Ridged:
                    // Inverts the billow noise to create sharp ridges
                    noiseValue = 1f - Mathf.Abs(sample * 2f - 1f);
                    break;
            }

            noiseHeight += noiseValue * amplitude;

            amplitude *= persistence;
            frequency *= lacunarity;
        }

        return noiseHeight;
    }

    private TerrainLayer[] GetTerrainLayers()
    {
        TerrainLayer[] layers = new TerrainLayer[terrainLayers.Length];
        for (int i = 0; i < terrainLayers.Length; i++)
        {
            layers[i] = terrainLayers[i].layer;
        }
        return layers;
    }

    private float[,,] GenerateSplatmap(float[,] heights)
    {
        // Sort layers by height to ensure correct evaluation order
        System.Array.Sort(terrainLayers, (a, b) => a.startHeight.CompareTo(b.startHeight));

        int heightmapHeight = heights.GetLength(0);
        int heightmapWidth = heights.GetLength(1);

        float[,,] splatmapData = new float[terrain.terrainData.alphamapWidth, terrain.terrainData.alphamapHeight, terrainLayers.Length];

        for (int y = 0; y < terrain.terrainData.alphamapHeight; y++)
        {
            for (int x = 0; x < terrain.terrainData.alphamapWidth; x++)
            {
                // Convert from alphamap to heightmap coordinates to sample the height
                float normX = (float)x / (terrain.terrainData.alphamapWidth - 1);
                float normY = (float)y / (terrain.terrainData.alphamapHeight - 1);
                float currentHeight = heights[Mathf.RoundToInt(normY * (heightmapHeight - 1)), Mathf.RoundToInt(normX * (heightmapWidth - 1))];

                float[] splatWeights = new float[terrainLayers.Length];

                // Find the two layers the current height falls between
                int primaryLayerIndex = 0;
                for (int i = 0; i < terrainLayers.Length; i++)
                {
                    if (currentHeight >= terrainLayers[i].startHeight)
                    {
                        primaryLayerIndex = i;
                    }
                }
                
                int nextLayerIndex = primaryLayerIndex + 1;

                // If the height is above the last layer, it's 100% the last layer
                if (nextLayerIndex >= terrainLayers.Length)
                {
                    splatWeights[primaryLayerIndex] = 1;
                }
                else // Otherwise, blend between the primary and the next layer
                {
                    float primaryLayerStartHeight = terrainLayers[primaryLayerIndex].startHeight;
                    float nextLayerStartHeight = terrainLayers[nextLayerIndex].startHeight;
                    
                    // Use InverseLerp to find the blend factor between the two layers
                    float blend = Mathf.InverseLerp(primaryLayerStartHeight, nextLayerStartHeight, currentHeight);
                    
                    splatWeights[primaryLayerIndex] = 1 - blend;
                    splatWeights[nextLayerIndex] = blend;
                }

                // Assign the calculated weights to the splatmap
                for (int i = 0; i < terrainLayers.Length; i++)
                {
                    splatmapData[y, x, i] = splatWeights[i];
                }
            }
        }
        return splatmapData;
    }
}
