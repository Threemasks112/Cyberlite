using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A small "RELOAD" tag floating above the player, with a ring that fills up while the gun reloads.
// It creates itself when the game starts, so it does not need to be added to any scene.
[RequireComponent(typeof(CanvasRenderer))]
public class CyberReloadIndicator : MaskableGraphic
{
    private const float RingSize = 22f;
    private const float RingThickness = 3f;
    private const float TrackPadding = 2f;
    private const float EdgeSoftness = 1f;
    private const int FullCircleSegments = 72;
    private const float FadeSpeed = 10f;
    private const float SearchInterval = 0.5f;

    private const float TagWidth = 112f;
    private const float TagHeight = 26f;
    private const float RingGap = 6f; // space between the text and the ring
    private const float FontSize = 13f;

    // How far above the player's feet the tag floats, in world units
    private const float HeightAbovePlayer = 1f;

    private static readonly Color TrackColor = new Color(0.03f, 0.04f, 0.07f, 0.8f);
    private static readonly Color Cyan = new Color(0.133f, 0.902f, 1f, 1f);
    private static readonly Color OutlineColor = new Color(0.027f, 0.039f, 0.071f, 1f);
    private static readonly Color TextColor = new Color(0.902f, 0.984f, 1f, 1f);

    private Canvas parentCanvas;
    private RectTransform canvasRect;
    private new RectTransform tag;
    private CanvasGroup tagGroup;
    private GunLogic[] guns = new GunLogic[0];
    private Transform player;
    private float nextSearch;
    private float progress;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        GameObject root = new GameObject("CyberReloadIndicator", typeof(Canvas), typeof(CanvasScaler));
        DontDestroyOnLoad(root);

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5; // above the HUD, below the pause, death and loading screens

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        // Tag: the label on the left and the ring on the right, with no background
        RectTransform tagRect = NewRect("ReloadTag", root.transform);
        tagRect.anchorMin = Vector2.zero;
        tagRect.anchorMax = Vector2.zero;
        tagRect.pivot = new Vector2(0.5f, 0f);
        tagRect.sizeDelta = new Vector2(TagWidth, TagHeight);
        CanvasGroup group = tagRect.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        RectTransform labelRect = NewRect("Label", tagRect);
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = new Vector2(-(RingSize + RingGap), 0f);
        TextMeshProUGUI label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = FindMenuFont();
        if (font != null) label.font = font;
        label.text = "RELOAD";
        label.fontSize = FontSize;
        label.characterSpacing = 4f;
        label.color = TextColor;
        label.alignment = TextAlignmentOptions.MidlineRight; // sits right up against the ring
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;

        // A thin dark outline keeps the text readable over bright floors, now that there is no box behind it
        label.outlineWidth = 0.25f;
        label.outlineColor = OutlineColor;

        RectTransform ringRect = NewRect("Ring", tagRect);
        ringRect.anchorMin = new Vector2(1f, 0.5f);
        ringRect.anchorMax = new Vector2(1f, 0.5f);
        ringRect.pivot = new Vector2(1f, 0.5f);
        ringRect.sizeDelta = new Vector2(RingSize, RingSize);
        ringRect.anchoredPosition = Vector2.zero;
        ringRect.gameObject.AddComponent<CyberReloadIndicator>();
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject created = new GameObject(name, typeof(RectTransform));
        created.transform.SetParent(parent, false);
        return (RectTransform)created.transform;
    }

    // Uses the menus' Orbitron font when the scene has it loaded, otherwise TextMeshPro's default font
    private static TMP_FontAsset FindMenuFont()
    {
        foreach (TMP_FontAsset font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (font.name == "Orbitron-Bold SDF") return font;
        }

        return null;
    }

    protected override void Awake()
    {
        base.Awake();

        raycastTarget = false;
        parentCanvas = GetComponentInParent<Canvas>();
        canvasRect = (RectTransform)parentCanvas.transform;
        tag = (RectTransform)transform.parent;
        tagGroup = tag.GetComponent<CanvasGroup>();
    }

    private void Update()
    {
        if (tagGroup == null) return;

        GunLogic reloadingGun = FindReloadingGun();

        // Hidden while time is stopped (menus), between rooms and after death
        bool show = reloadingGun != null && player != null && Time.timeScale > 0f
            && !MapGenerator.IsTransitioning && !PlayerHealth.PlayerIsDead;

        tagGroup.alpha = Mathf.MoveTowards(tagGroup.alpha, show ? 1f : 0f, FadeSpeed * Time.unscaledDeltaTime);
        if (tagGroup.alpha <= 0f) return;

        if (reloadingGun != null) SetProgress(reloadingGun.ReloadProgress);
        FollowPlayer();
    }

    private GunLogic FindReloadingGun()
    {
        if (Time.unscaledTime >= nextSearch)
        {
            nextSearch = Time.unscaledTime + SearchInterval;
            guns = FindObjectsByType<GunLogic>(FindObjectsSortMode.None);

            PlayerController controller = FindFirstObjectByType<PlayerController>();
            player = controller != null ? controller.transform : null;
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

    private void FollowPlayer()
    {
        Camera cam = Camera.main;
        if (cam == null || player == null) return;

        Vector3 screen = cam.WorldToScreenPoint(player.position + Vector3.up * HeightAbovePlayer);
        if (screen.z < 0f) return; // behind the camera

        Vector2 position = (Vector2)screen / parentCanvas.scaleFactor;
        Vector2 canvasSize = canvasRect.rect.size;

        // Stays fully on screen when the player is near an edge
        position.x = Mathf.Clamp(position.x, TagWidth * 0.5f, canvasSize.x - TagWidth * 0.5f);
        position.y = Mathf.Clamp(position.y, 0f, canvasSize.y - TagHeight);

        tag.anchoredPosition = position;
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
        DrawArc(vh, center, fillInner, fillOuter, Mathf.Clamp01(progress), Cyan);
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
