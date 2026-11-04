using System.Collections;
using UnityEngine;
using TMPro;

public class GlitchTitle : MonoBehaviour
{
    public TextMeshProUGUI titleText; 

    [Header("Timing")]
    public float minTimeBetweenGlitches = 1.5f;
    public float maxTimeBetweenGlitches = 4f;
    public float glitchDuration = 0.3f;
    public float glitchFrameTime = 0.04f; 

    [Header("Glitch_Look")]
    public float maxOffset = 8f;          
    public int lettersToSwap = 2;
    public string glitchSymbols = "#$%&@!?/\\<>[]{}01";
    public Color glitchColor1 = Color.cyan;
    public Color glitchColor2 = Color.magenta;

    private string originalText;
    private Color originalColor;
    private Vector2 originalPosition;
    private RectTransform rectTransform;

    void Awake()
    {
        if (titleText == null)
        {
            titleText = GetComponent<TextMeshProUGUI>();
        }
        rectTransform = titleText.rectTransform;
        originalText = titleText.text;
        originalColor = titleText.color;
        originalPosition = rectTransform.anchoredPosition;
    }

    void OnEnable()
    {
        StartCoroutine(GlitchLoop());
    }

    void OnDisable()
    {
        ResetTitle(); 
    }

    private IEnumerator GlitchLoop()
    {
        while (true)
        {
            
            yield return new WaitForSecondsRealtime(Random.Range(minTimeBetweenGlitches, maxTimeBetweenGlitches));

            float elapsed = 0f;
            while (elapsed < glitchDuration)
            {
                GlitchFrame();
                yield return new WaitForSecondsRealtime(glitchFrameTime);
                elapsed += glitchFrameTime;
            }

            ResetTitle();
        }
    }

    private void GlitchFrame()
    {
        
        rectTransform.anchoredPosition = originalPosition + new Vector2(
            Random.Range(-maxOffset, maxOffset),
            Random.Range(-maxOffset * 0.5f, maxOffset * 0.5f));

        
        char[] letters = originalText.ToCharArray();
        for (int i = 0; i < lettersToSwap; i++)
        {
            int index = Random.Range(0, letters.Length);
            if (letters[index] != ' ')
            {
                letters[index] = glitchSymbols[Random.Range(0, glitchSymbols.Length)];
            }
        }
        titleText.text = new string(letters);

        
        titleText.color = Random.value > 0.5f ? glitchColor1 : glitchColor2;
    }

    private void ResetTitle()
    {
        titleText.text = originalText;
        titleText.color = originalColor;
        rectTransform.anchoredPosition = originalPosition;
    }
}
