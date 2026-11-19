using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The cover shown between rooms. MapGenerator runs these steps in order: Cover, (room loads), Run, Uncover.
// Goes on UICanvas. Builds its own UI: a black screen, a bar that fills from right to left and a "Loading" label.
// Everything runs on unscaled time, because the game is frozen during it.
public class RoomLoadingScreen : MonoBehaviour
{
    public static RoomLoadingScreen Instance { get; private set; }

    [Header("Look")]
    [Tooltip("Orbitron-Bold SDF, same as the menus")]
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Color barColor = Color.white;
    [SerializeField] private Color barBackColor = new Color(1f, 1f, 1f, 0.15f);
    [SerializeField] private Vector2 barSize = new Vector2(600f, 12f);

    [Header("Timing (seconds)")]
    [Tooltip("How long the bar takes to fill. The new room loads during this")]
    [SerializeField] private float runLength = 1.6f;

    private GameObject panel;
    private RectTransform barFill;

    private void Awake()
    {
        Instance = this;
        Build();
        panel.SetActive(false);
    }

    public IEnumerator Cover()
    {
        SetProgress(0f);
        panel.transform.SetAsLastSibling();
        panel.SetActive(true);
        yield break;
    }

    public IEnumerator Run()
    {
        float elapsed = 0f;
        while (elapsed < runLength)
        {
            elapsed += Time.unscaledDeltaTime;
            SetProgress(Mathf.Clamp01(elapsed / runLength));
            yield return null;
        }

        SetProgress(1f);
    }

    public IEnumerator Uncover()
    {
        panel.SetActive(false);
        yield break;
    }

    // Right edge stays put, left edge moves left as progress goes up
    private void SetProgress(float progress)
    {
        barFill.anchorMin = new Vector2(1f - progress, 0f);
    }

    private void Build()
    {
        // Full screen black background
        panel = new GameObject("RoomLoadingScreen", typeof(RectTransform), typeof(Image));
        var panelRect = (RectTransform)panel.transform;
        panelRect.SetParent(transform, false);
        Stretch(panelRect);
        panel.GetComponent<Image>().color = Color.black;

        // Bar background, centred a little below the middle
        var back = new GameObject("BarBack", typeof(RectTransform), typeof(Image));
        var backRect = (RectTransform)back.transform;
        backRect.SetParent(panelRect, false);
        backRect.anchorMin = backRect.anchorMax = new Vector2(0.5f, 0.5f);
        backRect.sizeDelta = barSize;
        backRect.anchoredPosition = new Vector2(0f, -30f);
        back.GetComponent<Image>().color = barBackColor;

        // Bar fill, anchored to the right edge of the background
        var fill = new GameObject("BarFill", typeof(RectTransform), typeof(Image));
        barFill = (RectTransform)fill.transform;
        barFill.SetParent(backRect, false);
        Stretch(barFill);
        fill.GetComponent<Image>().color = barColor;

        // "Loading" label above the bar
        var label = new GameObject("LoadingText", typeof(RectTransform), typeof(TextMeshProUGUI));
        var labelRect = (RectTransform)label.transform;
        labelRect.SetParent(panelRect, false);
        labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0.5f);
        labelRect.sizeDelta = new Vector2(barSize.x, 60f);
        labelRect.anchoredPosition = new Vector2(0f, 20f);
        var text = label.GetComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = "Loading";
        text.fontSize = 36f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
