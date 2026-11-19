using UnityEngine;
using UnityEngine.UI;

// A UI panel shape with two cut corners. Drawn from vertices, so it needs no sprites and stays sharp at any resolution.
[RequireComponent(typeof(CanvasRenderer))]
public class CyberFrame : MaskableGraphic
{
    [SerializeField] private float chamfer = 16f;
    [SerializeField] private float border = 2f;
    [SerializeField] private Color fillColor = new Color(0.04f, 0.07f, 0.12f, 0.9f);
    [SerializeField] private Color borderColor = new Color(0.13f, 0.9f, 1f, 0.6f);

    public void Configure(float newChamfer, float newBorder, Color newFill, Color newBorderColor)
    {
        chamfer = newChamfer;
        border = newBorder;
        fillColor = newFill;
        borderColor = newBorderColor;
        raycastTarget = false;
        SetVerticesDirty();
    }

    private float lastScale;

    // The window size changes the canvas scale, and with it how thick the border needs to be
    private void LateUpdate()
    {
        if (border <= 0f || canvas == null || Mathf.Approximately(canvas.scaleFactor, lastScale)) return;
        lastScale = canvas.scaleFactor;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = GetPixelAdjustedRect();
        if (rect.width <= 0f || rect.height <= 0f) return;

        float cut = Mathf.Min(chamfer, rect.width * 0.5f, rect.height * 0.5f);
        // A border thinner than one screen pixel drops out on some edges, so never draw it thinner than that
        float minBorder = canvas != null && canvas.scaleFactor > 0f ? 1f / canvas.scaleFactor : 1f;
        float width = border > 0f ? Mathf.Max(border, minBorder) : 0f;
        float inset = Mathf.Min(width, rect.width * 0.5f, rect.height * 0.5f);

        Vector2[] outer = Outline(rect, cut);

        Rect innerRect = Rect.MinMaxRect(rect.xMin + inset, rect.yMin + inset, rect.xMax - inset, rect.yMax - inset);
        Vector2[] inner = Outline(innerRect, Mathf.Max(0f, cut - inset * 0.414f));

        Color32 fill = fillColor * color;
        Color32 line = borderColor * color;

        // Fill: a triangle fan over the inner shape
        for (int i = 0; i < inner.Length; i++) vh.AddVert(inner[i], fill, Vector4.zero);
        for (int i = 1; i < inner.Length - 1; i++) vh.AddTriangle(0, i, i + 1);

        // Border: a strip between the outer and inner shapes
        if (inset <= 0f) return;

        int start = vh.currentVertCount;
        for (int i = 0; i < outer.Length; i++)
        {
            vh.AddVert(outer[i], line, Vector4.zero);
            vh.AddVert(inner[i], line, Vector4.zero);
        }

        for (int i = 0; i < outer.Length; i++)
        {
            int next = (i + 1) % outer.Length;
            int a = start + i * 2;
            int b = start + i * 2 + 1;
            int c = start + next * 2;
            int d = start + next * 2 + 1;
            vh.AddTriangle(a, c, b);
            vh.AddTriangle(b, c, d);
        }
    }

    // Clockwise from the top left, with the top right and bottom left corners cut off
    private static Vector2[] Outline(Rect r, float cut)
    {
        return new[]
        {
            new Vector2(r.xMin, r.yMax),
            new Vector2(r.xMax - cut, r.yMax),
            new Vector2(r.xMax, r.yMax - cut),
            new Vector2(r.xMax, r.yMin),
            new Vector2(r.xMin + cut, r.yMin),
            new Vector2(r.xMin, r.yMin + cut)
        };
    }
}
