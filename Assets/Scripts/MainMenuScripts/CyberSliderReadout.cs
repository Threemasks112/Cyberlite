using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows a slider's value as a percentage next to it.
public class CyberSliderReadout : MonoBehaviour
{
    [SerializeField] private Slider slider;
    [SerializeField] private TMP_Text readout;

    public void Configure(Slider newSlider, TMP_Text newReadout)
    {
        slider = newSlider;
        readout = newReadout;
    }

    private void OnEnable()
    {
        slider.onValueChanged.AddListener(UpdateReadout);
        UpdateReadout(slider.value);
    }

    private void OnDisable()
    {
        slider.onValueChanged.RemoveListener(UpdateReadout);
    }

    private void UpdateReadout(float value)
    {
        readout.text = Mathf.RoundToInt(value * 100f) + "%";
    }
}
