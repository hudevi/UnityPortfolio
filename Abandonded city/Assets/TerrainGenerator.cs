using UnityEngine;

[ExecuteInEditMode]
public class TerrainGenerator : MonoBehaviour
{
    [Header("Sculpt Settings")]
    public float noiseScale = 0.05f;     // controls size of hills
    public float hillHeight = 8f;        // max height of hills
    public bool makeCentralDip = true;   // optional pond in the middle

    [ContextMenu("Sculpt Existing Terrain")]
    void SculptExistingTerrain()
    {
        Terrain terrain = GetComponent<Terrain>();
        if (terrain == null)
        {
            Debug.LogError("❌ No Terrain found on this GameObject. Attach this script to your terrain!");
            return;
        }

        TerrainData data = terrain.terrainData;
        int width = data.heightmapResolution;
        int height = data.heightmapResolution;

        float[,] heights = new float[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                float nx = (float)x / width;
                float ny = (float)y / height;

                // Generate rolling hills using Perlin noise
                float noise = Mathf.PerlinNoise(nx / noiseScale, ny / noiseScale);

                // Add optional dip (pond) in the center
                float dip = 0f;
                if (makeCentralDip)
                {
                    float dist = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.5f));
                    dip = Mathf.Clamp01(1f - dist * 3f) * 0.1f; // deeper in the middle
                }

                // Apply both
                float finalHeight = (noise * (hillHeight / data.size.y)) - dip;
                heights[y, x] = Mathf.Clamp01(finalHeight);
            }
        }

        // Apply the new heights to the existing terrain
        data.SetHeights(0, 0, heights);

        Debug.Log("✅ Terrain sculpting complete!");
    }
}
