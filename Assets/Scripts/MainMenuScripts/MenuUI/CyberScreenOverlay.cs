using UnityEngine;
using UnityEngine.UI;

// Full screen CRT finish: faint scanlines plus darkened edges. Keep this as the last child of the canvas.
[RequireComponent(typeof(CanvasRenderer))]
public class CyberScreenOverlay : MaskableGraphic
{
    [SerializeField] private float scanlineSpacing = 4f;
    [SerializeField] private float scanlineHeight = 1.5f;
    [SerializeField, Range(0f, 1f)] private float scanlineStrength = 0.14f;
    [SerializeField, Range(0f, 1f)] private float vignetteStrength = 0.6f;
    [SerializeField] private float vignetteSize = 260f;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect r = GetPixelAdjustedRect();
        if (r.width <= 0f || r.height <= 0f) return;

        Color32 line = new Color(0f, 0f, 0f, scanlineStrength);
        for (float y = r.yMin; y < r.yMax; y += scanlineSpacing)
        {
            AddGradient(vh, new Rect(r.xMin, y, r.width, scanlineHeight), line, line, line, line);
        }

        Color32 dark = new Color(0f, 0f, 0f, vignetteStrength);
        Color32 clear = new Color(0f, 0f, 0f, 0f);
        float size = Mathf.Min(vignetteSize, r.width * 0.5f, r.height * 0.5f);

        AddGradient(vh, new Rect(r.xMin, r.yMin, size, r.height), dark, dark, clear, clear);
        AddGradient(vh, new Rect(r.xMax - size, r.yMin, size, r.height), clear, clear, dark, dark);
        AddGradient(vh, new Rect(r.xMin, r.yMin, r.width, size), dark, clear, clear, dark);
        AddGradient(vh, new Rect(r.xMin, r.yMax - size, r.width, size), clear, dark, dark, clear);
    }

    private static void AddGradient(VertexHelper vh, Rect rect, Color32 bottomLeft, Color32 topLeft, Color32 topRight, Color32 bottomRight)
    {
        int start = vh.currentVertCount;

        vh.AddVert(new Vector3(rect.xMin, rect.yMin), bottomLeft, Vector4.zero);
        vh.AddVert(new Vector3(rect.xMin, rect.yMax), topLeft, Vector4.zero);
        vh.AddVert(new Vector3(rect.xMax, rect.yMax), topRight, Vector4.zero);
        vh.AddVert(new Vector3(rect.xMax, rect.yMin), bottomRight, Vector4.zero);

        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }
}
