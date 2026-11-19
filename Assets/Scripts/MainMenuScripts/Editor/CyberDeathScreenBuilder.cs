using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Restyles the death screen in the open scene to match the main menu and pause menu.
// Button events and scripts are kept. Safe to run again: everything it generates is named CY_ and gets rebuilt each time.
public static class CyberDeathScreenBuilder
{
    private const string ContentName = "DeathContent";
    private const float Left = CyberMenuBuilder.Left;
    private const float ButtonWidth = 460f;
    private const float ButtonHeight = 66f;
    private const float ReportSide = 36f;
    private const float ReportTop = 300f;
    private const float ReportHeight = 600f;
    private const float ReportFirstRow = 84f;
    private const float ReportRowHeight = 112f;

    [MenuItem("Tools/Cyberlite/Build Cyber Death Screen (Open Scene)")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Stop Play Mode before building the death screen.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!CyberMenuBuilder.LoadFonts()) return;

        Scene scene = SceneManager.GetActiveScene();
        DeathScreen deathScreen = Object.FindFirstObjectByType<DeathScreen>(FindObjectsInactive.Include);
        if (deathScreen == null)
        {
            Debug.LogError("The open scene has no DeathScreen script.");
            return;
        }

        SerializedObject settings = new SerializedObject(deathScreen);
        GameObject panelObject = settings.FindProperty("deathPanel").objectReferenceValue as GameObject;
        if (panelObject == null)
        {
            Debug.LogError("The DeathScreen script has no Death Panel assigned.", deathScreen);
            return;
        }

        Transform panel = CyberMenuBuilder.MakeContainer(panelObject.transform);
        Button restart = FindButton(panel, "Restart");
        Button mainMenu = FindButton(panel, "BackToMenu");
        Button quit = FindButton(panel, "QuitGame");
        TMP_Text title = FindTitle(panel);
        if (restart == null || mainMenu == null || quit == null || title == null)
        {
            Debug.LogError("The death panel needs a title text and the Restart, BackToMenu and QuitGame buttons.", panelObject);
            return;
        }

        BackUp(scene);
        CyberMenuBuilder.RemoveGenerated(panel);

        // The old background art is switched off, not deleted
        Transform oldBackground = panel.Find("Background");
        if (oldBackground != null) oldBackground.gameObject.SetActive(false);

        // Panel fades in as a whole (see DeathScreen), the content slides in on top
        if (panel.GetComponent<CanvasGroup>() == null) panel.gameObject.AddComponent<CanvasGroup>();
        BuildScrim(panel, CyberMenuBuilder.Magenta);

        Transform content = BuildContent(panel, title, restart.transform.parent);

        BuildAlertBars(content, CyberMenuBuilder.Magenta, "ERR 0x00DEAD  //  LINK TERMINATED");
        BuildHeader(content, title);
        BuildVitals(content);

        float top = 560f;
        const float step = 78f;
        CyberMenuBuilder.StyleButton(restart.transform, Left, top, ButtonWidth, ButtonHeight, "REBOOT RUN", "01", CyberMenuBuilder.Cyan, 24f);
        CyberMenuBuilder.StyleButton(mainMenu.transform, Left, top + step, ButtonWidth, ButtonHeight, "MAIN MENU", "02", CyberMenuBuilder.Cyan, 24f);
        CyberMenuBuilder.StyleButton(quit.transform, Left, top + step * 2f, ButtonWidth, ButtonHeight, "QUIT GAME", "03", CyberMenuBuilder.Magenta, 24f);

        TMP_Text hint = CyberMenuBuilder.NewText("CY_Hint", content, "ARROW KEYS TO SELECT  //  ENTER TO CONFIRM", CyberMenuBuilder.regular, 16f, CyberMenuBuilder.TextMuted, TextAlignmentOptions.MidlineLeft);
        CyberMenuBuilder.AnchorTopLeft(hint.rectTransform, Left, 960f, 700f, 30f);

        BuildReport(content, CyberMenuBuilder.Magenta, false);
        BuildOverlay(panel);

        content.GetComponent<CyberMenuPanel>().Configure(restart);
        settings.FindProperty("firstButton").objectReferenceValue = restart;
        settings.ApplyModifiedPropertiesWithoutUndo();

        // Drawn above the HUD and the pause menu
        panel.SetAsLastSibling();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Cyber death screen built in " + scene.name + ".");
    }

    private static void BackUp(Scene scene)
    {
        string folder = Path.GetDirectoryName(scene.path).Replace('\\', '/');
        string backupPath = folder + "/" + scene.name + "_BeforeDeathScreen.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backupPath) == null)
        {
            AssetDatabase.CopyAsset(scene.path, backupPath);
        }
    }

    // ---------- Layout ----------

    internal static void BuildScrim(Transform panel, Color tint)
    {
        RectTransform scrim = CyberMenuBuilder.NewRect("CY_Scrim", panel);
        CyberMenuBuilder.Stretch(scrim);
        scrim.SetAsFirstSibling();
        Color dark = CyberMenuBuilder.WithAlpha(CyberMenuBuilder.Background, 0.94f);
        scrim.gameObject.AddComponent<CyberFrame>().Configure(0f, 0f, dark, dark);

        // A faint colour wash, so the screen's mood reads at a glance
        RectTransform wash = CyberMenuBuilder.NewRect("CY_RedWash", scrim);
        CyberMenuBuilder.Stretch(wash);
        Color washColor = CyberMenuBuilder.WithAlpha(tint, 0.06f);
        wash.gameObject.AddComponent<CyberFrame>().Configure(0f, 0f, washColor, washColor);
    }

    // The title and buttons move into a container laid out in 1080-high units. It is not named CY_, so it survives a rebuild.
    private static Transform BuildContent(Transform panel, TMP_Text title, Transform buttonList)
    {
        Transform content = panel.Find(ContentName);
        if (content == null) content = CyberMenuBuilder.NewRect(ContentName, panel);

        content = CyberMenuBuilder.PreparePanel(content);
        if (content.GetComponent<CyberVirtualCanvas>() == null) content.gameObject.AddComponent<CyberVirtualCanvas>();
        content.SetAsLastSibling();

        title.transform.SetParent(content, false);

        if (buttonList != content)
        {
            // Layout groups would override the positions set by this builder
            VerticalLayoutGroup layout = buttonList.GetComponent<VerticalLayoutGroup>();
            if (layout != null) Object.DestroyImmediate(layout);
            ContentSizeFitter fitter = buttonList.GetComponent<ContentSizeFitter>();
            if (fitter != null) Object.DestroyImmediate(fitter);

            buttonList.SetParent(content, false);
            CyberMenuBuilder.MakeContainer(buttonList);
        }

        return content;
    }

    internal static void BuildAlertBars(Transform content, Color accent, string statusText)
    {
        Color bar = CyberMenuBuilder.WithAlpha(accent, 0.85f);
        EdgeBar("CY_TopBar", content, 1f, bar);
        EdgeBar("CY_BottomBar", content, 0f, bar);

        TMP_Text code = CyberMenuBuilder.NewText("CY_ErrorCode", content, statusText, CyberMenuBuilder.regular, 15f,
            CyberMenuBuilder.WithAlpha(accent, 0.85f), TextAlignmentOptions.MidlineRight);
        code.characterSpacing = 6f;
        RectTransform rect = code.rectTransform;
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.sizeDelta = new Vector2(700f, 30f);
        rect.anchoredPosition = new Vector2(-Left, -40f);
    }

    private static void EdgeBar(string name, Transform content, float edge, Color color)
    {
        RectTransform bar = CyberMenuBuilder.NewRect(name, content);
        bar.anchorMin = new Vector2(0f, edge);
        bar.anchorMax = new Vector2(1f, edge);
        bar.pivot = new Vector2(0.5f, edge);
        bar.sizeDelta = new Vector2(0f, 6f);
        bar.anchoredPosition = Vector2.zero;
        bar.gameObject.AddComponent<CyberFrame>().Configure(0f, 0f, color, color);
    }

    private static void BuildHeader(Transform content, TMP_Text title)
    {
        TMP_Text eyebrow = CyberMenuBuilder.NewText("CY_Eyebrow", content, "NEURAL LINK // SIGNAL LOST", CyberMenuBuilder.regular, 18f, CyberMenuBuilder.Magenta, TextAlignmentOptions.MidlineLeft);
        eyebrow.characterSpacing = 10f;
        CyberMenuBuilder.AnchorTopLeft(eyebrow.rectTransform, Left + 4f, 110f, 900f, 30f);

        CyberMenuBuilder.StyleText(title, "FLATLINED", CyberMenuBuilder.black, 76f, CyberMenuBuilder.TextBright, TextAlignmentOptions.MidlineLeft);
        title.fontSharedMaterial = CyberMenuBuilder.TitleMaterial();
        CyberMenuBuilder.AnchorTopLeft(title.rectTransform, Left, 140f, 900f, 130f);

        // Keeps the existing glitch effect, recoloured for this screen
        GlitchTitle glitch = title.GetComponent<GlitchTitle>();
        if (glitch == null) glitch = title.gameObject.AddComponent<GlitchTitle>();
        glitch.titleText = title as TextMeshProUGUI;
        glitch.glitchColor1 = CyberMenuBuilder.Magenta;
        glitch.glitchColor2 = CyberMenuBuilder.Cyan;
        glitch.minTimeBetweenGlitches = 0.8f;
        glitch.maxTimeBetweenGlitches = 2.5f;
        EditorUtility.SetDirty(glitch);

        RectTransform rule = CyberMenuBuilder.NewRect("CY_TitleRule", content);
        CyberMenuBuilder.AnchorTopLeft(rule, Left + 4f, 280f, 150f, 5f);
        rule.gameObject.AddComponent<CyberFrame>().Configure(0f, 0f, CyberMenuBuilder.Magenta, CyberMenuBuilder.Magenta);

        TMP_Text subtitle = CyberMenuBuilder.NewText("CY_Subtitle", content, "Vital signs lost. The run ends here.", CyberMenuBuilder.regular, 20f, CyberMenuBuilder.TextMuted, TextAlignmentOptions.MidlineLeft);
        CyberMenuBuilder.AnchorTopLeft(subtitle.rectTransform, Left + 4f, 304f, 620f, 40f);
    }

    private static void BuildVitals(Transform content)
    {
        RectTransform monitor = CyberMenuBuilder.NewRect("CY_Vitals", content);
        CyberMenuBuilder.AnchorTopLeft(monitor, Left, 372f, 620f, 150f);
        monitor.gameObject.AddComponent<CyberFrame>().Configure(14f, 1.5f,
            CyberMenuBuilder.WithAlpha(CyberMenuBuilder.Surface, 0.85f),
            CyberMenuBuilder.WithAlpha(CyberMenuBuilder.Magenta, 0.45f));

        TMP_Text bpm = CyberMenuBuilder.NewText("CY_Bpm", monitor, "VITALS // 000 BPM", CyberMenuBuilder.regular, 15f, CyberMenuBuilder.Magenta, TextAlignmentOptions.MidlineLeft);
        bpm.characterSpacing = 6f;
        CyberMenuBuilder.AnchorTopLeft(bpm.rectTransform, 22f, 12f, 400f, 26f);

        RectTransform line = CyberMenuBuilder.NewRect("CY_Flatline", monitor);
        CyberMenuBuilder.AnchorTopLeft(line, 22f, 46f, 576f, 88f);
        CyberFlatline flatline = line.gameObject.AddComponent<CyberFlatline>();
        flatline.color = CyberMenuBuilder.Magenta;
        flatline.raycastTarget = false;
        flatline.Configure(bpm);
    }

    internal static CyberRunReport BuildReport(Transform content, Color accent, bool includeCurrentRoom)
    {
        // Stretches with the screen width like the pause menu's run status, but keeps a fixed height below the title
        RectTransform frame = CyberMenuBuilder.NewRect("CY_RunReport", content);
        frame.anchorMin = new Vector2(0.52f, 1f);
        frame.anchorMax = new Vector2(0.92f, 1f);
        frame.pivot = new Vector2(0.5f, 1f);
        frame.sizeDelta = new Vector2(0f, ReportHeight);
        frame.anchoredPosition = new Vector2(0f, -ReportTop);
        frame.gameObject.AddComponent<CyberFrame>().Configure(30f, 1.5f,
            CyberMenuBuilder.WithAlpha(CyberMenuBuilder.Surface, 0.92f),
            CyberMenuBuilder.WithAlpha(accent, 0.5f));

        TMP_Text heading = CyberMenuBuilder.NewText("CY_Heading", frame, "RUN REPORT", CyberMenuBuilder.bold, 18f, accent, TextAlignmentOptions.MidlineLeft);
        heading.characterSpacing = 12f;
        CyberMenuBuilder.AnchorTopLeft(heading.rectTransform, ReportSide, 22f, 400f, 32f);

        TMP_Text rooms = AddReportRow(frame, "ROOMS CLEARED", ReportFirstRow, true);
        TMP_Text kills = AddReportRow(frame, "ENEMIES KILLED", ReportFirstRow + ReportRowHeight, true);
        TMP_Text level = AddReportRow(frame, "LEVEL REACHED", ReportFirstRow + ReportRowHeight * 2f, true);
        TMP_Text time = AddReportRow(frame, "TIME SURVIVED", ReportFirstRow + ReportRowHeight * 3f, false);

        TMP_Text seed = CyberMenuBuilder.NewText("CY_Seed", frame, "RUN SEED // --------", CyberMenuBuilder.regular, 14f, CyberMenuBuilder.TextMuted, TextAlignmentOptions.MidlineRight);
        RectTransform seedRect = seed.rectTransform;
        seedRect.anchorMin = new Vector2(0f, 0f);
        seedRect.anchorMax = new Vector2(1f, 0f);
        seedRect.pivot = new Vector2(0.5f, 0f);
        seedRect.offsetMin = new Vector2(ReportSide, 22f);
        seedRect.offsetMax = new Vector2(-ReportSide, 50f);

        CyberRunReport report = frame.gameObject.AddComponent<CyberRunReport>();
        report.Configure(rooms, kills, level, time, seed, includeCurrentRoom);
        return report;
    }

    private static TMP_Text AddReportRow(Transform frame, string label, float y, bool divider)
    {
        RectTransform row = CyberMenuBuilder.NewRect("CY_Row " + label, frame);
        row.anchorMin = new Vector2(0f, 1f);
        row.anchorMax = new Vector2(1f, 1f);
        row.pivot = new Vector2(0.5f, 1f);
        row.offsetMin = new Vector2(ReportSide, -y - ReportRowHeight);
        row.offsetMax = new Vector2(-ReportSide, -y);

        TMP_Text labelText = CyberMenuBuilder.NewText("CY_Label", row, label, CyberMenuBuilder.regular, 20f, CyberMenuBuilder.TextMuted, TextAlignmentOptions.MidlineLeft);
        CyberMenuBuilder.Stretch(labelText.rectTransform);

        TMP_Text value = CyberMenuBuilder.NewText("CY_Value", row, "--", CyberMenuBuilder.bold, 40f, CyberMenuBuilder.TextBright, TextAlignmentOptions.MidlineRight);
        CyberMenuBuilder.Stretch(value.rectTransform);

        if (divider)
        {
            RectTransform line = CyberMenuBuilder.NewRect("CY_Divider", row);
            line.anchorMin = new Vector2(0f, 0f);
            line.anchorMax = new Vector2(1f, 0f);
            line.pivot = new Vector2(0.5f, 0f);
            line.sizeDelta = new Vector2(0f, 1.5f);
            line.anchoredPosition = Vector2.zero;
            Color dividerColor = CyberMenuBuilder.WithAlpha(CyberMenuBuilder.TextMuted, 0.25f);
            line.gameObject.AddComponent<CyberFrame>().Configure(0f, 0f, dividerColor, dividerColor);
        }

        return value;
    }

    internal static void BuildOverlay(Transform panel)
    {
        RectTransform root = CyberMenuBuilder.NewRect("CY_OverlayRoot", panel);
        CyberMenuBuilder.Stretch(root);
        root.gameObject.AddComponent<CyberVirtualCanvas>();
        root.SetAsLastSibling();

        RectTransform overlay = CyberMenuBuilder.NewRect("CY_ScreenOverlay", root);
        CyberMenuBuilder.Stretch(overlay);
        overlay.gameObject.AddComponent<CyberScreenOverlay>().raycastTarget = false;
    }

    // ---------- Finding the template's objects ----------

    private static Button FindButton(Transform panel, string buttonName)
    {
        foreach (Button button in panel.GetComponentsInChildren<Button>(true))
        {
            if (button.name == buttonName) return button;
        }

        return null;
    }

    // The title is the text that is not part of a button
    private static TMP_Text FindTitle(Transform panel)
    {
        GlitchTitle glitch = panel.GetComponentInChildren<GlitchTitle>(true);
        if (glitch != null && glitch.GetComponent<TMP_Text>() != null) return glitch.GetComponent<TMP_Text>();

        foreach (TMP_Text text in panel.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.GetComponentInParent<Button>(true) == null && !text.name.StartsWith("CY_")) return text;
        }

        return null;
    }
}
