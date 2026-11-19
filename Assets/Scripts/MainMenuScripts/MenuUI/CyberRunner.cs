using UnityEngine;
using UnityEngine.UI;

// A neon stick figure running to the right, with two fading after-images behind it like the dash ghosts.
// Used on the room loading screen. Runs on unscaled time, because the game is frozen while it is shown.
[RequireComponent(typeof(CanvasRenderer))]
public class CyberRunner : MaskableGraphic
{
    [SerializeField] private float thickness = 5f;
    [Tooltip("How fast the legs and arms swing")]
    [SerializeField] private float strideSpeed = 14f;
    [SerializeField] private Color ghostColor = new Color(1f, 0.165f, 0.427f, 0.4f);
    [SerializeField] private float ghostSpacing = 28f;

    private float phase;

    private void Update()
    {
        if (!Application.isPlaying) return;

        phase += strideSpeed * Time.unscaledDeltaTime;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect r = GetPixelAdjustedRect();
        if (r.height <= 0f) return;

        Color farGhost = ghostColor;
        farGhost.a *= 0.45f;

        DrawFigure(vh, r, phase - 0.7f, new Vector2(-ghostSpacing * 2f, 0f), farGhost);
        DrawFigure(vh, r, phase - 0.35f, new Vector2(-ghostSpacing, 0f), ghostColor);
        DrawFigure(vh, r, phase, Vector2.zero, color);
    }

    private void DrawFigure(VertexHelper vh, Rect r, float p, Vector2 offset, Color32 c)
    {
        float h = r.height;
        float bob = Mathf.Abs(Mathf.Sin(p)) * 0.035f * h;

        Vector2 hip = new Vector2(r.center.x, r.yMin + 0.46f * h + bob) + offset;
        Vector2 neck = hip + new Vector2(0.09f * h, 0.3f * h); // leaning forward into the run
        Vector2 head = neck + new Vector2(0.035f * h, 0.1f * h);

        // Back limbs first, so the front ones are drawn on top
        Leg(vh, hip, p + Mathf.PI, h, c);
        Arm(vh, neck, p, h, c);

        AddLine(vh, hip, neck, thickness, c);
        AddSquare(vh, head, 0.13f * h, c);

        Leg(vh, hip, p, h, c);
        Arm(vh, neck, p + Mathf.PI, h, c);
    }

    private void Leg(VertexHelper vh, Vector2 hip, float p, float h, Color32 c)
    {
        float swing = Mathf.Sin(p) * 0.75f;
        float bend = Mathf.Max(0f, Mathf.Cos(p)) * 1.2f + 0.15f; // the knee folds most while the leg comes forward

        Vector2 knee = hip + Direction(swing) * (0.24f * h);
        Vector2 foot = knee + Direction(swing - bend) * (0.23f * h);

        AddLine(vh, hip, knee, thickness, c);
        AddLine(vh, knee, foot, thickness, c);
        AddSquare(vh, knee, thickness, c);
    }

    private void Arm(VertexHelper vh, Vector2 shoulder, float p, float h, Color32 c)
    {
        float swing = Mathf.Sin(p) * 0.9f;

        Vector2 elbow = shoulder + Direction(swing) * (0.16f * h);
        Vector2 hand = elbow + Direction(swing + 1.4f) * (0.14f * h);

        AddLine(vh, shoulder, elbow, thickness * 0.85f, c);
        AddLine(vh, elbow, hand, thickness * 0.85f, c);
        AddSquare(vh, elbow, thickness * 0.85f, c);
    }

    // 0 points straight down, positive angles point forward (to the right)
    private static Vector2 Direction(float angle)
    {
        return new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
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
        float half = size * 0.5f;
        int start = vh.currentVertCount;
        vh.AddVert(center + new Vector2(-half, -half), c, Vector4.zero);
        vh.AddVert(center + new Vector2(-half, half), c, Vector4.zero);
        vh.AddVert(center + new Vector2(half, half), c, Vector4.zero);
        vh.AddVert(center + new Vector2(half, -half), c, Vector4.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }
}
