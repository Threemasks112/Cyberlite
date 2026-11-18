using UnityEngine;

// Lets a panel be laid out in 1080-high units on any canvas, without changing the canvas scaler the HUD relies on.
[RequireComponent(typeof(RectTransform))]
public class CyberVirtualCanvas : MonoBehaviour
{
    private const float VirtualHeight = 1080f;

    private RectTransform rectTransform;
    private RectTransform parentRect;
    private Vector2 lastParentSize;

    private void Awake()
    {
        rectTransform = (RectTransform)transform;
        parentRect = (RectTransform)transform.parent;
    }

    private void OnEnable()
    {
        Fit();
    }

    private void LateUpdate()
    {
        if (parentRect.rect.size != lastParentSize) Fit();
    }

    private void Fit()
    {
        Vector2 parentSize = parentRect.rect.size;
        lastParentSize = parentSize;
        if (parentSize.x <= 0f || parentSize.y <= 0f) return;

        float scale = parentSize.y / VirtualHeight;

        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.sizeDelta = new Vector2(parentSize.x / scale, VirtualHeight);
        rectTransform.localScale = new Vector3(scale, scale, 1f);
    }
}
