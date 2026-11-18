using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Restyles the pause menu in Game_Update_Pause_UI to match the main menu. Button events and scripts are kept.
// Safe to run again: everything it generates is named CY_ and gets rebuilt each time.
public static class CyberPauseMenuBuilder
{
    private const string ScenePath = "Assets/Scenes/Game_Update_Pause_UI.unity";
    private const string BackupPath = "Assets/Scenes/Game_Update_Pause_UI_Backup.unity";

    private const float StatusSide = 36f;
    private const float StatusRowHeight = 132f;

    [MenuItem("Tools/Cyberlite/Build Cyber Pause Menu")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Stop Play Mode before building the pause menu.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!CyberMenuBuilder.LoadFonts()) return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BackupPath) == null)
        {
            AssetDatabase.CopyAsset(ScenePath, BackupPath);
        }

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        PauseMenu pauseMenu = Object.FindFirstObjectByType<PauseMenu>();
        if (pauseMenu == null)
        {
            Debug.LogError("Could not find the PauseMenu script in " + ScenePath);
            return;
        }

        Transform canvas = pauseMenu.transform;
        CyberMenuBuilder.RemoveGenerated(canvas);

        BuildBackdrop(canvas, pauseMenu.PauseMenuPanel.transform.GetSiblingIndex());
        BuildPausePanel(pauseMenu.PauseMenuPanel.transform);
        BuildOptionsPanel(pauseMenu.OptionsPanel.transform);
        BuildSoundsPanel(pauseMenu.SoundsPanelPause.transform);
        BuildVideoPanel(pauseMenu.VideoPanelPause.transform);

        // This invisible full screen image sits on top of the menu and must not catch clicks
        Transform damageScreen = canvas.Find("DamageScreen");
        if (damageScreen != null) damageScreen.GetComponent<Image>().raycastTarget = false;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Cyber pause menu built. Original scene saved as " + BackupPath);
    }

    // ---------- Screens ----------

    private static void BuildBackdrop(Transform canvas, int siblingIndex)
    {
        RectTransform root = CyberMenuBuilder.NewRect("CY_PauseBackdrop", canvas);
        CyberMenuBuilder.Stretch(root);
        root.SetSiblingIndex(siblingIndex);
        root.gameObject.AddComponent<CanvasGroup>();

        RectTransform scrim = CyberMenuBuilder.NewRect("CY_Scrim", root);
        CyberMenuBuilder.Stretch(scrim);
        Color dark = CyberMenuBuilder.WithAlpha(CyberMenuBuilder.Background, 0.86f);
        scrim.gameObject.AddComponent<CyberFrame>().Configure(0f, 0f, dark, dark);

        RectTransform statusRoot = CyberMenuBuilder.NewRect("CY_StatusRoot", root);
        CyberMenuBuilder.Stretch(statusRoot);
        statusRoot.gameObject.AddComponent<CyberVirtualCanvas>();
        BuildRunStatus(statusRoot);

        RectTransform overlayRoot = CyberMenuBuilder.NewRect("CY_PauseOverlay", canvas);
        CyberMenuBuilder.Stretch(overlayRoot);
        overlayRoot.gameObject.AddComponent<CyberVirtualCanvas>();
        overlayRoot.SetAsLastSibling();

        RectTransform overlay = CyberMenuBuilder.NewRect("CY_ScreenOverlay", overlayRoot);
        CyberMenuBuilder.Stretch(overlay);
        overlay.gameObject.AddComponent<CyberScreenOverlay>().raycastTarget = false;

        // The HUD fades out while paused, because the run status panel shows the same information
        GameObject hud = canvas.Find("GameUI").gameObject;
        CanvasGroup hudGroup = hud.GetComponent<CanvasGroup>();
        if (hudGroup == null) hudGroup = hud.AddComponent<CanvasGroup>();
        hudGroup.alpha = 1f;

        root.gameObject.AddComponent<CyberPauseBackdrop>().Configure(new[] { scrim.gameObject, statusRoot.gameObject, overlayRoot.gameObject }, hudGroup);
    }

    private static void BuildRunStatus(Transform parent)
    {
        RectTransform frame = CyberMenuBuilder.NewRect("CY_RunStatus", parent);
        frame.anchorMin = new Vector2(0.47f, 0.09f);
        frame.anchorMax = new Vector2(0.96f, 0.91f);
        frame.offsetMin = Vector2.zero;
        frame.offsetMax = Vector2.zero;
        frame.gameObject.AddComponent<CyberFrame>().Configure(30f, 1.5f,
            CyberMenuBuilder.WithAlpha(CyberMenuBuilder.Surface, 0.9f),
            CyberMenuBuilder.WithAlpha(CyberMenuBuilder.Cyan, 0.45f));

        TMP_Text heading = CyberMenuBuilder.NewText("CY_Heading", frame, "RUN STATUS", CyberMenuBuilder.bold, 18f, CyberMenuBuilder.Cyan, TextAlignmentOptions.MidlineLeft);
        heading.characterSpacing = 12f;
        CyberMenuBuilder.AnchorTopLeft(heading.rectTransform, StatusSide, 20f, 400f, 32f);

        TMP_Text health = AddStatusRow(frame, "HEALTH", 76f, 64f);

        RectTransform track = StatusRow(frame, "CY_HealthTrack", 146f, 14f);
        track.gameObject.AddComponent<CyberFrame>().Configure(0f, 0f, CyberMenuBuilder.SurfaceRaised, CyberMenuBuilder.SurfaceRaised);

        RectTransform fill = CyberMenuBuilder.NewRect("CY_HealthFill", track);
        CyberMenuBuilder.Stretch(fill);
        fill.anchorMax = new Vector2(0f, 1f);
        CyberFrame fillFrame = fill.gameObject.AddComponent<CyberFrame>();
        fillFrame.Configure(0f, 0f, Color.white, Color.white);

        const float firstRow = 196f;
        TMP_Text damage = AddStatusRow(frame, "DAMAGE", firstRow, StatusRowHeight);
        TMP_Text fireRate = AddStatusRow(frame, "FIRE RATE", firstRow + StatusRowHeight, StatusRowHeight);
        TMP_Text magazine = AddStatusRow(frame, "MAGAZINE", firstRow + StatusRowHeight * 2f, StatusRowHeight);
        TMP_Text critChance = AddStatusRow(frame, "CRIT CHANCE", firstRow + StatusRowHeight * 3f, StatusRowHeight);
        TMP_Text critDamage = AddStatusRow(frame, "CRIT DAMAGE", firstRow + StatusRowHeight * 4f, StatusRowHeight);

        frame.gameObject.AddComponent<CyberRunStatus>().Configure(health, fill, fillFrame,
            CyberMenuBuilder.Cyan, CyberMenuBuilder.Magenta, damage, fireRate, magazine, critChance, critDamage);
    }

    private static void BuildPausePanel(Transform panel)
    {
        panel = PreparePanel(panel);

        TMP_Text title = FindText(panel, "PauseMenuText");
        title.transform.SetParent(panel, false);
        CyberMenuBuilder.StyleText(title, "GAME PAUSED", CyberMenuBuilder.black, 66f, CyberMenuBuilder.TextBright, TextAlignmentOptions.MidlineLeft);
        title.fontSharedMaterial = CyberMenuBuilder.TitleMaterial();
        CyberMenuBuilder.AnchorTopLeft(title.rectTransform, CyberMenuBuilder.Left, 150f, 780f, 130f);

        RectTransform rule = CyberMenuBuilder.NewRect("CY_TitleRule", panel);
        CyberMenuBuilder.AnchorTopLeft(rule, CyberMenuBuilder.Left + 4f, 288f, 150f, 5f);
        rule.gameObject.AddComponent<CyberFrame>().Configure(0f, 0f, CyberMenuBuilder.Magenta, CyberMenuBuilder.Magenta);

        Transform buttons = PrepareList(panel.Find("ListButtonsPause"));

        const float top = 350f;
        const float step = 78f;
        float x = CyberMenuBuilder.Left;

        Button resume = CyberMenuBuilder.StyleButton(buttons.Find("ResumeGame"), x, top, 460f, 66f, "RESUME", "01", CyberMenuBuilder.Cyan, 24f);
        CyberMenuBuilder.StyleButton(buttons.Find("Options"), x, top + step, 460f, 66f, "OPTIONS", "02", CyberMenuBuilder.Cyan, 24f);
        CyberMenuBuilder.StyleButton(buttons.Find("EndRUN"), x, top + step * 2f, 460f, 66f, "END RUN", "03", CyberMenuBuilder.Magenta, 24f);
        CyberMenuBuilder.StyleButton(buttons.Find("QuitGame"), x, top + step * 3f, 460f, 66f, "QUIT GAME", "04", CyberMenuBuilder.Magenta, 24f);

        TMP_Text hint = CyberMenuBuilder.NewText("CY_Hint", panel, "ESC TO RESUME", CyberMenuBuilder.regular, 16f, CyberMenuBuilder.TextMuted, TextAlignmentOptions.MidlineLeft);
        CyberMenuBuilder.AnchorTopLeft(hint.rectTransform, x, 960f, 460f, 30f);

        panel.GetComponent<CyberMenuPanel>().Configure(resume);
    }

    private static void BuildOptionsPanel(Transform panel)
    {
        panel = PreparePanel(panel);
        CyberMenuBuilder.BuildWindow(panel, MoveHeader(panel, "PauseMenuText"), "OPTIONS");

        Transform buttons = PrepareList(panel.Find("ListButtonsPause"));
        float x = CyberMenuBuilder.ContentLeft;
        float width = CyberMenuBuilder.ContentWidth;

        Button sounds = CyberMenuBuilder.StyleButton(buttons.Find("Audio_Button"), x, 290f, width, 66f, "SOUNDS", "01", CyberMenuBuilder.Cyan, 24f);
        CyberMenuBuilder.StyleButton(buttons.Find("Resolution"), x, 368f, width, 66f, "VIDEO", "02", CyberMenuBuilder.Cyan, 24f);
        CyberMenuBuilder.StyleBackButton(panel.Find("BackToPause"), x, 220f, "BACK");

        panel.GetComponent<CyberMenuPanel>().Configure(sounds);
    }

    private static void BuildSoundsPanel(Transform panel)
    {
        panel = PreparePanel(panel);
        CyberMenuBuilder.BuildWindow(panel, MoveHeader(panel, "SoundsMenuTExt"), "SOUNDS");

        Transform labels = CyberMenuBuilder.MakeContainer(panel.Find("TextBOX"));
        Transform sliders = PrepareList(panel.Find("Sliders"));

        Slider master = CyberMenuBuilder.StyleSliderRow(labels.Find("MasterText"), sliders.Find("MasterVolume"), "MASTER", 280f);
        CyberMenuBuilder.StyleSliderRow(labels.Find("MusicText"), sliders.Find("MusicVolume "), "MUSIC", 430f);
        CyberMenuBuilder.StyleSliderRow(labels.Find("SfxText"), sliders.Find("SFXvolume"), "SOUND EFFECTS", 580f);

        CyberMenuBuilder.StyleBackButton(panel.Find("BackToOptionsSounds"), CyberMenuBuilder.ContentLeft, 220f, "BACK");
        panel.GetComponent<CyberMenuPanel>().Configure(master);
    }

    private static void BuildVideoPanel(Transform panel)
    {
        panel = PreparePanel(panel);
        CyberMenuBuilder.BuildWindow(panel, MoveHeader(panel, "VideoPauseMenu"), "VIDEO");

        Transform group = CyberMenuBuilder.MakeContainer(panel.Find("VideoResolution changer"));

        TMP_Text label = group.Find("Text (TMP)").GetComponent<TMP_Text>();
        CyberMenuBuilder.StyleText(label, "VIDEO FORMAT", CyberMenuBuilder.regular, 22f, CyberMenuBuilder.TextMuted, TextAlignmentOptions.MidlineLeft);
        CyberMenuBuilder.AnchorTopLeft(label.rectTransform, CyberMenuBuilder.ContentLeft, 280f, CyberMenuBuilder.ContentWidth, 36f);

        TMP_Dropdown dropdown = CyberMenuBuilder.StyleDropdown(group.Find("Dropdown"));

        CyberMenuBuilder.StyleBackButton(panel.Find("BackToPause"), CyberMenuBuilder.ContentLeft, 220f, "BACK");
        panel.GetComponent<CyberMenuPanel>().Configure(dropdown);
    }

    // ---------- Shared pieces ----------

    private static Transform PreparePanel(Transform panel)
    {
        Transform container = CyberMenuBuilder.PreparePanel(panel);

        if (container.GetComponent<CyberVirtualCanvas>() == null) container.gameObject.AddComponent<CyberVirtualCanvas>();

        // The old background art is switched off, not deleted
        Transform oldBackground = container.Find("Background");
        if (oldBackground != null) oldBackground.gameObject.SetActive(false);

        return container;
    }

    // Layout groups would override the positions set by this builder
    private static Transform PrepareList(Transform list)
    {
        VerticalLayoutGroup layout = list.GetComponent<VerticalLayoutGroup>();
        if (layout != null) Object.DestroyImmediate(layout);
        return CyberMenuBuilder.MakeContainer(list);
    }

    // Headers live inside the old background, so they move out before it is switched off
    private static TMP_Text MoveHeader(Transform panel, string headerName)
    {
        TMP_Text header = FindText(panel, headerName);
        header.transform.SetParent(panel, false);
        return header;
    }

    private static TMP_Text FindText(Transform panel, string textName)
    {
        foreach (TMP_Text text in panel.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.name == textName) return text;
        }

        throw new MissingReferenceException("Could not find " + textName + " under " + panel.name);
    }

    private static TMP_Text AddStatusRow(Transform frame, string label, float y, float height)
    {
        RectTransform row = StatusRow(frame, "CY_Row " + label, y, height);

        TMP_Text labelText = CyberMenuBuilder.NewText("CY_Label", row, label, CyberMenuBuilder.regular, 22f, CyberMenuBuilder.TextMuted, TextAlignmentOptions.MidlineLeft);
        CyberMenuBuilder.Stretch(labelText.rectTransform);

        TMP_Text value = CyberMenuBuilder.NewText("CY_Value", row, "--", CyberMenuBuilder.bold, 34f, CyberMenuBuilder.TextBright, TextAlignmentOptions.MidlineRight);
        CyberMenuBuilder.Stretch(value.rectTransform);
        return value;
    }

    // A row that stretches across the status panel, measured from the panel's top edge
    private static RectTransform StatusRow(Transform frame, string name, float y, float height)
    {
        RectTransform row = CyberMenuBuilder.NewRect(name, frame);
        row.anchorMin = new Vector2(0f, 1f);
        row.anchorMax = new Vector2(1f, 1f);
        row.pivot = new Vector2(0.5f, 1f);
        row.offsetMin = new Vector2(StatusSide, -y - height);
        row.offsetMax = new Vector2(-StatusSide, -y);
        return row;
    }
}
