using System.Collections.Generic;
using UnityEngine;

public class FogVisionSource : MonoBehaviour
{
    [SerializeField] private float visionRadius = 10f;

    private static readonly List<FogVisionSource> all = new List<FogVisionSource>();
    public static IReadOnlyList<FogVisionSource> All => all;

    private int[] cachedCells;

    public float VisionRadius => visionRadius;
    public int[] CachedCells => cachedCells;
    public bool CacheReady => cachedCells != null;

    public void BuildCache(FogOfWar fog)
    {
        float cell = fog.CellSize;
        int res = fog.Size;
        float rCells = visionRadius / cell;
        int r = Mathf.CeilToInt(rCells);
        float rSq = rCells * rCells;

        Vector2 g0 = fog.WorldToGrid(transform.position);
        int cx = Mathf.RoundToInt(g0.x);
        int cy = Mathf.RoundToInt(g0.y);

        List<int> cells = new List<int>((2 * r + 1) * (2 * r + 1));

        for (int dz = -r; dz <= r; dz++)
        {
            for (int dx = -r; dx <= r; dx++)
            {
                if (dx * dx + dz * dz > rSq) continue;

                int gx = cx + dx;
                int gy = cy + dz;
                if (gx < 0 || gy < 0 || gx >= res || gy >= res) continue;

                cells.Add(gy * res + gx);
            }
        }

        cachedCells = cells.ToArray();
    }

    public void InvalidateCache() => cachedCells = null;

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);
}
