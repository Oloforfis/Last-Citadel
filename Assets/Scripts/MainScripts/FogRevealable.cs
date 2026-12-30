using UnityEngine;

[DisallowMultipleComponent]
public class FogRevealable : MonoBehaviour
{
    [Header("Что скрывать")]
    [SerializeField] private bool hideWhenUnexplored = true;
    [SerializeField] private bool hideWhenNotVisible = false;

    private Renderer[] renderers;
    private Canvas[] canvases;
    private bool shown = true;
    private float timer;

    void Awake()
    {
        CollectRenderers();
    }

    void CollectRenderers()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        canvases = GetComponentsInChildren<Canvas>(true);
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = 0.25f + Random.value * 0.15f;

        if (FogOfWar.Instance == null) return;

        bool show = true;
        if (hideWhenUnexplored && !FogOfWar.Instance.IsExplored(transform.position))
            show = false;
        if (show && hideWhenNotVisible && !FogOfWar.Instance.IsVisible(transform.position))
            show = false;

        if (show == shown) return;
        shown = show;
        foreach (Renderer r in renderers) r.enabled = show;
        foreach (Canvas c in canvases) c.enabled = show;
    }
}
