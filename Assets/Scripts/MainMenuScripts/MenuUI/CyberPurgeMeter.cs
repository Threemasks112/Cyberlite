using TMPro;
using UnityEngine;

// Victory screen meter: fills up to 100% when the screen opens, then the readout blinks.
// Runs on unscaled time, because the game is frozen while the victory screen is open.
public class CyberPurgeMeter : MonoBehaviour
{
    [SerializeField] private RectTransform fill;
    [SerializeField] private TMP_Text readout;
    [SerializeField] private string label = "THREAT PURGE";
    [SerializeField] private float fillLength = 1.6f;
    [SerializeField] private float startDelay = 0.3f;

    private float time;

    public void Configure(RectTransform newFill, TMP_Text newReadout)
    {
        fill = newFill;
        readout = newReadout;
    }

    private void OnEnable()
    {
        time = 0f;
        Apply();
    }

    private void Update()
    {
        time += Time.unscaledDeltaTime;
        Apply();
    }

    private void Apply()
    {
        float t = Mathf.Clamp01((time - startDelay) / fillLength);
        float eased = 1f - (1f - t) * (1f - t) * (1f - t);

        if (fill != null) fill.anchorMax = new Vector2(eased, 1f);
        if (readout == null) return;

        int percent = Mathf.RoundToInt(eased * 100f);
        readout.text = label + " // " + percent.ToString("000") + "%";

        // Blinks once it is full
        Color c = readout.color;
        c.a = t < 1f || Mathf.Sin(time * 5f) > 0f ? 1f : 0.35f;
        readout.color = c;
    }
}
