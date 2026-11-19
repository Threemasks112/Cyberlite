using UnityEngine;
using UnityEngine.UI;

// A ring next to the mouse pointer that fills up while the gun reloads.
// It creates itself when the game starts, so it does not need to be added to any scene.
[RequireComponent(typeof(CanvasRenderer))]
public class CyberReloadIndicator : MaskableGraphic
{
    private const float RingSize = 46f;
    private const float RingThickness = 5f;
    private const float TrackPadding = 2f;
    private const float EdgeSoftness = 1f;
    private const int FullCircleSegments = 72;
    private const float FadeSpeed = 10f;
    private const float GunSearchInterval = 0.5f;

    private static readonly Vector2 PointerOffset = new Vector2(38f, -38f);
    private static readonly Color TrackColor = new Color(0.03f, 0.04f, 0.07f, 0.8f);
    private static readonly Color FillColor = new Color(0.13f, 0.9f, 1f, 1f);

    private Canvas parentCanvas;
    private RectTransform canvasRect;
    private GunLogic[] guns = new GunLogic[0];
    private float nextGunSearch;
    private float progress;
    private float alpha;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        GameObject root = new GameObject("CyberReloadIndicator", typeof(Canvas), typeof(CanvasScaler));
        DontDestroyOnLoad(root);

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        GameObject ring = new GameObject("Ring", typeof(RectTransform));
        ring.transform.SetParent(root.transform, false);
        ring.AddComponent<CyberReloadIndicator>();
    }

    protected override void Awake()
    {
        base.Awake();

        raycastTarget = false;
        parentCanvas = GetComponentInParent<Canvas>();
        canvasRect = (RectTransform)parentCanvas.transform;

        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.zero;
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.sizeDelta = new Vector2(RingSize, RingSize);

        canvasRenderer.SetAlpha(0f);
    }

    private void Update()
    {
        GunLogic reloadingGun = FindReloadingGun();

        // Time stops in the pause and upgrade menus, so the ring hides there
        bool show = reloadingGun != null && Time.timeScale > 0f;
        alpha = Mathf.MoveTowards(alpha, show ? 1f : 0f, FadeSpeed * Time.unscaledDeltaTime);
        canvasRenderer.SetAlpha(alpha);

        if (alpha <= 0f) return;

        SetProgress(reloadingGun != null ? reloadingGun.ReloadProgress : 1f);
        FollowPointer();
    }

    private GunLogic FindReloadingGun()
    {
        if (Time.unscaledTime >= nextGunSearch)
        {
            nextGunSearch = Time.unscaledTime + GunSearchInterval;
            guns = FindObjectsByType<GunLogic>(FindObjectsSortMode.None);
        }

        foreach (GunLogic gun in guns)
        {
            if (gun != null && gun.isActiveAndEnabled && gun.IsReloading) return gun;
        }

        return null;
    }

    private void SetProgress(float value)
    {
        if (Mathf.Approximately(progress, value)) return;

        progress = value;
        SetVerticesDirty();
    }

    private void FollowPointer()
    {
        Vector2 position = (Vector2)Input.mousePosition / parentCanvas.scaleFactor + PointerOffset;
        Vector2 canvasSize = canvasRect.rect.size;
        float edge = RingSize * 0.5f;

        // Stays fully on screen when the pointer is near an edge
        position.x = Mathf.Clamp(position.x, edge, canvasSize.x - edge);
        position.y = Mathf.Clamp(position.y, edge, canvasSize.y - edge);

        rectTransform.anchoredPosition = position;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = GetPixelAdjustedRect();
        Vector2 center = rect.center;
        float outer = Mathf.Min(rect.width, rect.height) * 0.5f - EdgeSoftness;
        float fillOuter = outer - TrackPadding;
        float fillInner = fillOuter - RingThickness;

        DrawArc(vh, center, fillInner - TrackPadding, outer, 1f, TrackColor);
        DrawArc(vh, center, fillInner, fillOuter, Mathf.Clamp01(progress), FillColor);
    }

    // Draws clockwise from the top of the ring, with softly faded edges
    private void DrawArc(VertexHelper vh, Vector2 center, float inner, float outer, float fraction, Color arcColor)
    {
        if (fraction <= 0f) return;

        Color32 solid = arcColor * color;
        Color32 clear = solid;
        clear.a = 0;

        int segments = Mathf.Max(1, Mathf.CeilToInt(FullCircleSegments * fraction));
        int start = vh.currentVertCount;

        for (int i = 0; i <= segments; i++)
        {
            float angle = Mathf.PI * 0.5f - Mathf.PI * 2f * fraction * i / segments;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            vh.AddVert(center + direction * (inner - EdgeSoftness), clear, Vector4.zero);
            vh.AddVert(center + direction * inner, solid, Vector4.zero);
            vh.AddVert(center + direction * outer, solid, Vector4.zero);
            vh.AddVert(center + direction * (outer + EdgeSoftness), clear, Vector4.zero);
        }

        for (int i = 0; i < segments; i++)
        {
            for (int band = 0; band < 3; band++)
            {
                int a = start + i * 4 + band;
                int b = a + 1;
                int c = a + 4;
                int d = c + 1;
                vh.AddTriangle(a, c, b);
                vh.AddTriangle(b, c, d);
            }
        }
    }
}
