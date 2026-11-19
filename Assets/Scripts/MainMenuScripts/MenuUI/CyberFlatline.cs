using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Heart monitor line for the death screen: a few last beats get drawn left to right, then the line goes flat.
// Runs on unscaled time, because the game is frozen while the death screen is open.
[RequireComponent(typeof(CanvasRenderer))]
public class CyberFlatline : MaskableGraphic
{
    private const float StartBpm = 96f;

    // x goes 0 to 1 across the graphic, y is -1 to 1 from the middle line
    private static readonly Vector2[] Trace =
    {
        new Vector2(0f, 0f), new Vector2(0.07f, 0f),
        new Vector2(0.09f, 0.15f), new Vector2(0.11f, 0f), new Vector2(0.14f, 0f),
        new Vector2(0.155f, -0.35f), new Vector2(0.175f, 1f), new Vector2(0.195f, -0.65f), new Vector2(0.215f, 0f),
        new Vector2(0.30f, 0f),
        new Vector2(0.32f, 0.1f), new Vector2(0.34f, 0f), new Vector2(0.37f, 0f),
        new Vector2(0.385f, -0.2f), new Vector2(0.405f, 0.55f), new Vector2(0.425f, -0.3f), new Vector2(0.445f, 0f),
        new Vector2(0.53f, 0f),
        new Vector2(0.545f, -0.08f), new Vector2(0.56f, 0.18f), new Vector2(0.575f, -0.06f), new Vector2(0.59f, 0f),
        new Vector2(1f, 0f)
    };

    [SerializeField] private TMP_Text bpmText;
    [SerializeField] private float thickness = 3f;
    [SerializeField] private float drawLength = 1.8f;

    private float time;

    public void Configure(TMP_Text newBpmText)
    {
        bpmText = newBpmText;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        time = 0f;
        UpdateBpm(0f);
        SetVerticesDirty();
    }

    private void Update()
    {
        if (!Application.isPlaying) return;

        time += Time.unscaledDeltaTime;
        UpdateBpm(Mathf.Clamp01(time / drawLength));
        SetVerticesDirty(); // the end point keeps blinking after the line is drawn
    }

    private void UpdateBpm(float progress)
    {
        if (bpmText == null) return;

        // Beats slow down as the line is drawn, and reach zero on the flat part
        float bpm = Mathf.Lerp(StartBpm, 0f, Mathf.Clamp01(progress / 0.6f));
        bpmText.text = "VITALS // " + Mathf.RoundToInt(bpm).ToString("000") + " BPM";
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect r = GetPixelAdjustedRect();
        if (r.width <= 0f || r.height <= 0f) return;

        float progress = Application.isPlaying ? Mathf.Clamp01(time / drawLength) : 1f;
        float cutX = r.xMin + progress * r.width;

        Color32 guide = WithAlpha(color, color.a * 0.15f);
        AddLine(vh, new Vector2(r.xMin, r.center.y), new Vector2(r.xMax, r.center.y), 1f, guide);

        Color32 lineColor = color;
        Vector2 head = Point(r, Trace[0]);
        for (int i = 1; i < Trace.Length; i++)
        {
            Vector2 a = Point(r, Trace[i - 1]);
            Vector2 b = Point(r, Trace[i]);
            if (a.x >= cutX) break;

            if (b.x > cutX) b = Vector2.Lerp(a, b, (cutX - a.x) / (b.x - a.x));

            AddLine(vh, a, b, thickness, lineColor);
            AddSquare(vh, b, thickness, lineColor); // fills the gap at sharp corners
            head = b;
        }

        // Bright point at the front of the line, blinking once it has gone flat
        float blink = progress < 1f ? 1f : (Mathf.Sin(time * 6f) > 0f ? 1f : 0.25f);
        AddSquare(vh, head, thickness * 3f, WithAlpha(Color.white, blink));
    }

    private static Vector2 Point(Rect r, Vector2 normalized)
    {
        return new Vector2(r.xMin + normalized.x * r.width, r.center.y + normalized.y * r.height * 0.5f);
    }

    private static Color WithAlpha(Color c, float alpha)
    {
        c.a = alpha;
        return c;
    }

    private static void AddLine(VertexHelper vh, Vector2 a, Vector2 b, float width, Color32 c)
    {
        Vector2 direction = b - a;
        if (direction.sqrMagnitude < 0.0001f) return;

        direction.Normalize();
        Vector2 side = new Vector2(-direction.y, direction.x) * (width * 0.5f);

        int start = vh.currentVertCount;
        vh.AddVert(a - side, c, Vector4.zero);
        vh.AddVert(a + side, c, Vector4.zero);
        vh.AddVert(b + side, c, Vector4.zero);
        vh.AddVert(b - side, c, Vector4.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }

    private static void AddSquare(VertexHelper vh, Vector2 center, float size, Color32 c)
    {
        float h = size * 0.5f;
        int start = vh.currentVertCount;
        vh.AddVert(center + new Vector2(-h, -h), c, Vector4.zero);
        vh.AddVert(center + new Vector2(-h, h), c, Vector4.zero);
        vh.AddVert(center + new Vector2(h, h), c, Vector4.zero);
        vh.AddVert(center + new Vector2(h, -h), c, Vector4.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }
}
