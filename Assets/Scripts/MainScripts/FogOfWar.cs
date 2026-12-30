using System.Collections.Generic;
using UnityEngine;

public class FogOfWar : MonoBehaviour
{
    public static FogOfWar Instance;

    [Header("Карта")]
    [SerializeField] private Vector3 mapCenter;
    [SerializeField] private Vector2 mapSize = new(60f, 60f);

    [Header("Качество/производительность")]
    [SerializeField] private int resolution = 256;
    [SerializeField] private float updateInterval = 0.1f;
    [SerializeField] private float fadeSpeed = 6f;

    [Header("Обзор")]
    [SerializeField] private float sightRadius = 8f;
    [SerializeField] private List<Transform> viewers;

    private bool[] visibleNow;
    private bool[] inVisibleList;
    private bool[] activeFlags;
    private byte[] exploredMap;
    private float[] currentAlpha;
    private float[] targetAlpha;

    private readonly List<int> activeList = new List<int>();
    private readonly List<int> visibleList = new List<int>();

    private Texture2D fogTexture;
    private Material fogMaterial;
    private Color32[] pixels;
    private float timer;

    public int Size => resolution;
    public float CellSize => mapSize.x / resolution;

    void Awake()
    {
        Instance = this;

        int count = resolution * resolution;
        exploredMap = new byte[count];
        currentAlpha = new float[count];
        targetAlpha = new float[count];
        visibleNow = new bool[count];
        inVisibleList = new bool[count];
        activeFlags = new bool[count];

        for (int i = 0; i < count; i++)
        {
            exploredMap[i] = 2;
            currentAlpha[i] = 1f;
            targetAlpha[i] = 1f;
        }

        AlignPlane();

        fogTexture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 4
        };

        pixels = new Color32[count];

        fogMaterial = GetComponent<Renderer>().material;
        fogMaterial.mainTexture = fogTexture;
        FillPixels();
    }

    void OnDestroy()
    {
        if (fogMaterial != null) Destroy(fogMaterial);
        if (fogTexture != null) Destroy(fogTexture);
    }

    private void AlignPlane()
    {
        transform.position = new Vector3(mapCenter.x, transform.position.y, mapCenter.z);
        transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        transform.localScale = new Vector3(mapSize.x / 10f, 1f, mapSize.y / 10f);
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer = updateInterval;
        RecalculateVisibility();
        FadeAndApply();
    }


    void RecalculateVisibility()
    {
        for (int k = visibleList.Count - 1; k >= 0; k--)
        {
            int i = visibleList[k];
            visibleNow[i] = false;
            inVisibleList[i] = false;
            SetTarget(i, 0.45f);
        }
        visibleList.Clear();

        foreach (Transform viewer in viewers)
            if (viewer != null) StampVisible(viewer.position, sightRadius);

        foreach (FogVisionSource src in FogVisionSource.All)
        {
            if (src == null || !src.CacheReady) continue;

            int[] cells = src.CachedCells;
            for (int c = 0; c < cells.Length; c++)
                MarkVisible(cells[c]);
        }

        int budget = 3;
        foreach (FogVisionSource src in FogVisionSource.All)
        {
            if (src == null || src.CacheReady) continue;
            src.BuildCache(this);
            if (--budget <= 0) break;
        }
    }

    void StampVisible(Vector3 center, float radius)
    {
        Vector2 g0 = WorldToGrid(center);
        int cx = Mathf.RoundToInt(g0.x);
        int cy = Mathf.RoundToInt(g0.y);

        float cell = CellSize;
        int r = Mathf.CeilToInt(radius / cell);
        float rSq = (radius / cell) * (radius / cell);

        for (int dz = -r; dz <= r; dz++)
        {
            for (int dx = -r; dx <= r; dx++)
            {
                if (dx * dx + dz * dz > rSq) continue;

                int gx = cx + dx;
                int gy = cy + dz;
                if (gx < 0 || gy < 0 || gx >= resolution || gy >= resolution) continue;

                MarkVisible(gy * resolution + gx);
            }
        }
    }

    private void MarkVisible(int i)
    {
        visibleNow[i] = true;
        exploredMap[i] = 0;

        if (!inVisibleList[i])
        {
            inVisibleList[i] = true;
            visibleList.Add(i);
        }

        SetTarget(i, 0f);
    }

    private void SetTarget(int i, float value)
    {
        if (targetAlpha[i] == value) return;

        targetAlpha[i] = value;
        if (!activeFlags[i])
        {
            activeFlags[i] = true;
            activeList.Add(i);
        }
    }

    void FadeAndApply()
    {
        if (activeList.Count == 0) return;

        float delta = fadeSpeed * updateInterval;

        for (int k = activeList.Count - 1; k >= 0; k--)
        {
            int i = activeList[k];
            currentAlpha[i] = Mathf.MoveTowards(currentAlpha[i], targetAlpha[i], delta);

            if (Mathf.Abs(currentAlpha[i] - targetAlpha[i]) <= 0.004f)
            {
                currentAlpha[i] = targetAlpha[i];
                activeFlags[i] = false;
                activeList.RemoveAt(k);
            }
        }

        FillPixels();
    }

    void FillPixels()
    {
        for (int i = 0; i < pixels.Length; i++)
        {
            byte a = (byte)(currentAlpha[i] * 255f);
            pixels[i] = new Color32(10, 12, 16, a);
        }
        fogTexture.SetPixels32(pixels);
        fogTexture.Apply(true);
    }

    public Vector2 WorldToGrid(Vector3 world)
    {
        float x = (world.x - (mapCenter.x - mapSize.x * 0.5f)) / mapSize.x * resolution;
        float y = (world.z - (mapCenter.z - mapSize.y * 0.5f)) / mapSize.y * resolution;
        return new Vector2(x, y);
    }

    public bool IsVisible(Vector3 world)
    {
        Vector2 g = WorldToGrid(world);
        int x = Mathf.RoundToInt(g.x), y = Mathf.RoundToInt(g.y);
        if (x < 0 || y < 0 || x >= resolution || y >= resolution) return false;
        return visibleNow[y * resolution + x];
    }

    public bool IsExplored(Vector3 world) => exploredMap[GridIndex(world)] != 2;

    int GridIndex(Vector3 world)
    {
        Vector2 g = WorldToGrid(world);
        int x = Mathf.Clamp(Mathf.RoundToInt(g.x), 0, resolution - 1);
        int y = Mathf.Clamp(Mathf.RoundToInt(g.y), 0, resolution - 1);
        return y * resolution + x;
    }
}
