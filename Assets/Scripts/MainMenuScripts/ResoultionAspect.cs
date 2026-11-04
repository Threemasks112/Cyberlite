using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ResoultionAspect : MonoBehaviour
{
    
    [SerializeField] private TMP_Dropdown screenModeDropdown;

    private const string ScreenModeKey = "ScreenMode";

   
    private readonly FullScreenMode[] screenModes =
    {
        FullScreenMode.FullScreenWindow, // 0 = Fullscreen
        FullScreenMode.Windowed          // 1 = Windowed
    };

    
    void Start()
    {
        screenModeDropdown.ClearOptions();
        screenModeDropdown.AddOptions(new List<string> { "Fullscreen", "Windowed" });

        
        int savedIndex = PlayerPrefs.GetInt(ScreenModeKey, 0);
        screenModeDropdown.SetValueWithoutNotify(savedIndex);
        screenModeDropdown.RefreshShownValue();

        screenModeDropdown.onValueChanged.AddListener(SetScreenMode);
        ApplyScreenMode(savedIndex);
    }

    
    public void SetScreenMode(int index)
    {
        ApplyScreenMode(index);
        PlayerPrefs.SetInt(ScreenModeKey, index);
        PlayerPrefs.Save();
    }

    private void ApplyScreenMode(int index)
    {
        FullScreenMode mode = screenModes[index];

        if (mode == FullScreenMode.Windowed)
        {
            
            Screen.SetResolution(1280, 720, mode);
        }
        else
        {
            Resolution native = Screen.currentResolution;
            Screen.SetResolution(native.width, native.height, mode);
        }
    }
}
