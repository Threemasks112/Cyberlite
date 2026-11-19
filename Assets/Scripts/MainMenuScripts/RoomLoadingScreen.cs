using System.Collections;
using TMPro;
using UnityEngine;

// The cover shown between rooms. MapGenerator runs these steps in order: Cover, (room loads), Run, Uncover.
// Goes on UICanvas next to DeathScreen. Everything runs on unscaled time, because the game is frozen during it.
public class RoomLoadingScreen : MonoBehaviour
{
    public static RoomLoadingScreen Instance { get; private set; }

    [SerializeField] private GameObject panel;
    [SerializeField] private CanvasGroup panelGroup;
    [SerializeField] private RectTransform runner;
    [SerializeField] private RectTransform trackFill;
    [SerializeField] private TMP_Text routeText;
    [SerializeField] private TMP_Text statusText;

    [Header("Timing (seconds)")]
    [SerializeField] private float fadeInLength = 0.25f;
    [Tooltip("How long the runner takes to cross. The new room loads during this")]
    [SerializeField] private float runLength = 1.6f;
    [SerializeField] private float fadeOutLength = 0.35f;

    public void Configure(GameObject newPanel, CanvasGroup group, RectTransform newRunner, RectTransform fill, TMP_Text route, TMP_Text status)
    {
        panel = newPanel;
        panelGroup = group;
        runner = newRunner;
        trackFill = fill;
        routeText = route;
        statusText = status;
    }

    private void Awake()
    {
        Instance = this;
        if (panel != null) panel.SetActive(false);
    }

    public IEnumerator Cover(string fromRoom, string toRoom)
    {
        if (panel == null) yield break;

        if (routeText != null) routeText.text = fromRoom + "  >>  " + toRoom;
        SetProgress(0f);
        panel.SetActive(true);

        yield return Fade(0f, 1f, fadeInLength);
    }

    public IEnumerator Run()
    {
        if (panel == null) yield break;

        float elapsed = 0f;
        while (elapsed < runLength)
        {
            elapsed += Time.unscaledDeltaTime;
            SetProgress(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / runLength)));
            yield return null;
        }

        SetProgress(1f);
    }

    public IEnumerator Uncover()
    {
        if (panel == null) yield break;

        yield return Fade(1f, 0f, fadeOutLength);
        panel.SetActive(false);
    }

    private IEnumerator Fade(float from, float to, float length)
    {
        if (panelGroup == null) yield break;

        float elapsed = 0f;
        while (elapsed < length)
        {
            elapsed += Time.unscaledDeltaTime;
            panelGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / length));
            yield return null;
        }

        panelGroup.alpha = to;
    }

    private void SetProgress(float progress)
    {
        if (runner != null)
        {
            runner.anchorMin = new Vector2(progress, runner.anchorMin.y);
            runner.anchorMax = new Vector2(progress, runner.anchorMax.y);
        }

        if (trackFill != null) trackFill.anchorMax = new Vector2(progress, 1f);

        if (statusText != null)
        {
            statusText.text = "SYNCING ROOM DATA // " + Mathf.RoundToInt(progress * 100f).ToString("000") + "%";
        }
    }
}
