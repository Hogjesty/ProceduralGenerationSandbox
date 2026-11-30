using UnityEngine;

public class TController : MonoBehaviour {

    [Range(0f, 500f)] 
    [SerializeField] private float height;
    
    [Range(1f, 2f)]
    [SerializeField] private float divisor = 1.5f;
    private void OnValidate()
    {
        TerrainData data = GetComponent<Terrain>().terrainData;
        int resolution = data.heightmapResolution;

        float[,] heights = new float[resolution, resolution];

        int center = resolution / 2;

        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                // Відстань від цієї точки до центру в кроках сітки.
                float distance = Vector2.Distance(
                    new Vector2(x, z),
                    new Vector2(center, center)
                );

                // Кожен крок від центру зменшує висоту вдвічі.
                float pointHeight = height / Mathf.Pow(divisor, distance);

                heights[z, x] = Mathf.Clamp01(pointHeight / data.size.y);
            }
        }

        data.SetHeights(0, 0, heights);
    }
}