using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ResoultionAspect : MonoBehaviour
{

    [SerializeField] private TMP_Dropdown screenModeDropdown;

    [Tooltip("Optional: dropdown listing the connected monitors so the player can move the game to another screen.")]
    [SerializeField] private TMP_Dropdown monitorDropdown;

    private const string ScreenModeKey = "ScreenMode";


    private readonly FullScreenMode[] screenModes =
    {
        FullScreenMode.FullScreenWindow, // 0 = Fullscreen
        FullScreenMode.Windowed          // 1 = Windowed
    };

    private readonly List<DisplayInfo> displays = new List<DisplayInfo>();
    private bool isMovingWindow;


    void Start()
    {
        screenModeDropdown.ClearOptions();
        screenModeDropdown.AddOptions(new List<string> { "Fullscreen", "Windowed" });


        int savedIndex = PlayerPrefs.GetInt(ScreenModeKey, 0);
        screenModeDropdown.SetValueWithoutNotify(savedIndex);
        screenModeDropdown.RefreshShownValue();

        screenModeDropdown.onValueChanged.AddListener(SetScreenMode);
        ApplyScreenMode(savedIndex);

        SetupMonitorDropdown();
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

    // ---------------------------------------------------------------
    // MONITOR SELECTION
    // ---------------------------------------------------------------

    private void SetupMonitorDropdown()
    {
        if (monitorDropdown == null) return;

        RefreshMonitorList();
        monitorDropdown.onValueChanged.AddListener(SetMonitor);
    }

    /// <summary>Rebuilds the monitor list (call again if a monitor is plugged in / out).</summary>
    public void RefreshMonitorList()
    {
        if (monitorDropdown == null) return;

        displays.Clear();
        Screen.GetDisplayLayout(displays);

        var options = new List<string>();
        for (int i = 0; i < displays.Count; i++)
        {
            DisplayInfo d = displays[i];
            options.Add($"Monitor {i + 1}  ({d.width}x{d.height})");
        }

        if (options.Count == 0) options.Add("Monitor 1");

        monitorDropdown.ClearOptions();
        monitorDropdown.AddOptions(options);

        // Show the monitor the game is currently on (Unity remembers it between launches)
        int current = Mathf.Max(0, displays.IndexOf(Screen.mainWindowDisplayInfo));
        monitorDropdown.SetValueWithoutNotify(current);
        monitorDropdown.RefreshShownValue();

        // Nothing to pick if there is only one screen
        monitorDropdown.interactable = displays.Count > 1;
    }

    public void SetMonitor(int index)
    {
        if (isMovingWindow || index < 0 || index >= displays.Count) return;
        StartCoroutine(MoveToMonitor(displays[index]));
    }

    private IEnumerator MoveToMonitor(DisplayInfo display)
    {
        isMovingWindow = true;

        // Fullscreen: top-left corner of the monitor. Windowed: center the window in its work area.
        Vector2Int position = Vector2Int.zero;
        if (Screen.fullScreenMode == FullScreenMode.Windowed)
        {
            position = new Vector2Int(
                Mathf.Max(0, (display.workArea.width - Screen.width) / 2),
                Mathf.Max(0, (display.workArea.height - Screen.height) / 2));
        }

        AsyncOperation move = Screen.MoveMainWindowTo(display, position);
        yield return move;

        // Re-apply the current mode so fullscreen matches the new monitor's native resolution
        ApplyScreenMode(PlayerPrefs.GetInt(ScreenModeKey, 0));

        isMovingWindow = false;
    }
}
