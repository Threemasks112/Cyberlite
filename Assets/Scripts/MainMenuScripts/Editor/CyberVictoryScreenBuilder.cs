using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the victory screen in the open scene, in the same style as the death screen but in cyan.
// The panel, title and buttons are created once and kept; everything named CY_ gets rebuilt each time, so it is safe to run again.
public static class CyberVictoryScreenBuilder
{
    private const string PanelName = "VictoryPanel";
    private const string ContentName = "VictoryContent";
    private const string TitleName = "VictoryTitle";
    private const string ButtonListName = "VictoryButtons";
    private const float Left = CyberMenuBuilder.Left;
    private const float ButtonWidth = 460f;
    private const float ButtonHeight = 66f;

    [MenuItem("Tools/Cyberlite/Build Cyber Victory Screen (Open Scene)")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Stop Play Mode before building the victory screen.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!CyberMenuBuilder.LoadFonts()) return;

        Scene scene = SceneManager.GetActiveScene();
        Transform canvas = FindCanvas();
        if (canvas == null)
        {
            Debug.LogError("The open scene needs the UICanvas with the DeathScreen or PauseMenu script on it.");
            return;
        }

        BackUp(scene);

        VictoryScreen victoryScreen = canvas.GetComponent<VictoryScreen>();
        if (victoryScreen == null) victoryScreen = canvas.gameObject.AddComponent<VictoryScreen>();

        Transform panel = canvas.Find(PanelName);
        if (panel == null) panel = CyberMenuBuilder.NewRect(PanelName, canvas);
        panel = CyberMenuBuilder.MakeContainer(panel);
        panel.gameObject.SetActive(true); // VictoryScreen hides it when the game starts
        CyberMenuBuilder.RemoveGenerated(panel);
        if (panel.GetComponent<CanvasGroup>() == null) panel.gameObject.AddComponent<CanvasGroup>();

        CyberDeathScreenBuilder.BuildScrim(panel, CyberMenuBuilder.Cyan);

        Transform content = panel.Find(ContentName);
        if (content == null) content = CyberMenuBuilder.NewRect(ContentName, panel);
        content = CyberMenuBuilder.PreparePanel(content);
        if (content.GetComponent<CyberVirtualCanvas>() == null) content.gameObject.AddComponent<CyberVirtualCanvas>();
        content.SetAsLastSibling();

        CyberDeathScreenBuilder.BuildAlertBars(content, CyberMenuBuilder.Cyan, "STATUS 0x00C1EA  //  RUN COMPLETE");
        BuildHeader(content);
        BuildPurgeMeter(content);

        Transform buttonList = content.Find(ButtonListName);
        if (buttonList == null) buttonList = CyberMenuBuilder.NewRect(ButtonListName, content);
        buttonList = CyberMenuBuilder.MakeContainer(buttonList);

        Button newRun = FindOrCreateButton(buttonList, "NewRun", victoryScreen.RestartGame);
        Button mainMenu = FindOrCreateButton(buttonList, "BackToMenu", victoryScreen.GoToMainMenu);
        Button quit = FindOrCreateButton(buttonList, "QuitGame", victoryScreen.QuitGame);

        float top = 560f;
        const float step = 78f;
        CyberMenuBuilder.StyleButton(newRun.transform, Left, top, ButtonWidth, ButtonHeight, "NEW RUN", "01", CyberMenuBuilder.Cyan, 24f);
        CyberMenuBuilder.StyleButton(mainMenu.transform, Left, top + step, ButtonWidth, ButtonHeight, "MAIN MENU", "02", CyberMenuBuilder.Cyan, 24f);
        CyberMenuBuilder.StyleButton(quit.transform, Left, top + step * 2f, ButtonWidth, ButtonHeight, "QUIT GAME", "03", CyberMenuBuilder.Magenta, 24f);

        TMP_Text hint = CyberMenuBuilder.NewText("CY_Hint", content, "ARROW KEYS TO SELECT  //  ENTER TO CONFIRM", CyberMenuBuilder.regular, 16f, CyberMenuBuilder.TextMuted, TextAlignmentOptions.MidlineLeft);
        CyberMenuBuilder.AnchorTopLeft(hint.rectTransform, Left, 960f, 700f, 30f);

        CyberDeathScreenBuilder.BuildReport(content, CyberMenuBuilder.Cyan, true);
        CyberDeathScreenBuilder.BuildOverlay(panel);

        content.GetComponent<CyberMenuPanel>().Configure(newRun);
        victoryScreen.Configure(panel.gameObject, newRun);
        EditorUtility.SetDirty(victoryScreen);

        // Drawn above the HUD and the pause menu
        panel.SetAsLastSibling();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Cyber victory screen built in " + scene.name + ".");
    }

    private static Transform FindCanvas()
    {
        DeathScreen deathScreen = Object.FindFirstObjectByType<DeathScreen>(FindObjectsInactive.Include);
        if (deathScreen != null) return deathScreen.transform;

        PauseMenu pauseMenu = Object.FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
        return pauseMenu != null ? pauseMenu.transform : null;
    }

    private static void BackUp(Scene scene)
    {
        string folder = Path.GetDirectoryName(scene.path).Replace('\\', '/');
        string backupPath = folder + "/" + scene.name + "_BeforeVictoryScreen.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backupPath) == null)
        {
            AssetDatabase.CopyAsset(scene.path, backupPath);
        }
    }

    // ---------- Layout ----------

    private static void BuildHeader(Transform content)
    {
        TMP_Text eyebrow = CyberMenuBuilder.NewText("CY_Eyebrow", content, "THREAT NEUTRALIZED // BOSS OFFLINE", CyberMenuBuilder.regular, 18f, CyberMenuBuilder.Cyan, TextAlignmentOptions.MidlineLeft);
        eyebrow.characterSpacing = 10f;
        CyberMenuBuilder.AnchorTopLeft(eyebrow.rectTransform, Left + 4f, 110f, 900f, 30f);

        Transform titleTransform = content.Find(TitleName);
        TMP_Text title = titleTransform != null
            ? titleTransform.GetComponent<TMP_Text>()
            : CyberMenuBuilder.NewText(TitleName, content, "", CyberMenuBuilder.black, 72f, CyberMenuBuilder.TextBright, TextAlignmentOptions.MidlineLeft);

        CyberMenuBuilder.StyleText(title, "RUN COMPLETE", CyberMenuBuilder.black, 72f, CyberMenuBuilder.TextBright, TextAlignmentOptions.MidlineLeft);
        title.fontSharedMaterial = CyberMenuBuilder.TitleMaterial();
        CyberMenuBuilder.AnchorTopLeft(title.rectTransform, Left, 140f, 900f, 130f);

        GlitchTitle glitch = title.GetComponent<GlitchTitle>();
        if (glitch == null) glitch = title.gameObject.AddComponent<GlitchTitle>();
        glitch.titleText = title as TextMeshProUGUI;
        glitch.glitchColor1 = CyberMenuBuilder.Cyan;
        glitch.glitchColor2 = CyberMenuBuilder.Magenta;
        glitch.minTimeBetweenGlitches = 2f;
        glitch.maxTimeBetweenGlitches = 5f;
        EditorUtility.SetDirty(glitch);

        RectTransform rule = CyberMenuBuilder.NewRect("CY_TitleRule", content);
        CyberMenuBuilder.AnchorTopLeft(rule, Left + 4f, 280f, 150f, 5f);
        rule.gameObject.AddComponent<CyberFrame>().Configure(0f, 0f, CyberMenuBuilder.Cyan, CyberMenuBuilder.Cyan);

        TMP_Text subtitle = CyberMenuBuilder.NewText("CY_Subtitle", content, "The sector boss is down. You made it out alive.", CyberMenuBuilder.regular, 20f, CyberMenuBuilder.TextMuted, TextAlignmentOptions.MidlineLeft);
        CyberMenuBuilder.AnchorTopLeft(subtitle.rectTransform, Left + 4f, 304f, 620f, 40f);
    }

    private static void BuildPurgeMeter(Transform content)
    {
        RectTransform monitor = CyberMenuBuilder.NewRect("CY_Purge", content);
        CyberMenuBuilder.AnchorTopLeft(monitor, Left, 372f, 620f, 150f);
        monitor.gameObject.AddComponent<CyberFrame>().Configure(14f, 1.5f,
            CyberMenuBuilder.WithAlpha(CyberMenuBuilder.Surface, 0.85f),
            CyberMenuBuilder.WithAlpha(CyberMenuBuilder.Cyan, 0.45f));

        TMP_Text readout = CyberMenuBuilder.NewText("CY_PurgeReadout", monitor, "THREAT PURGE // 000%", CyberMenuBuilder.regular, 15f, CyberMenuBuilder.Cyan, TextAlignmentOptions.MidlineLeft);
        readout.characterSpacing = 6f;
        CyberMenuBuilder.AnchorTopLeft(readout.rectTransform, 22f, 12f, 500f, 26f);

        RectTransform track = CyberMenuBuilder.NewRect("CY_PurgeTrack", monitor);
        CyberMenuBuilder.AnchorTopLeft(track, 22f, 62f, 576f, 22f);
        track.gameObject.AddComponent<CyberFrame>().Configure(0f, 0f, CyberMenuBuilder.SurfaceRaised, CyberMenuBuilder.SurfaceRaised);

        RectTransform fill = CyberMenuBuilder.NewRect("CY_PurgeFill", track);
        CyberMenuBuilder.Stretch(fill);
        fill.anchorMax = new Vector2(0f, 1f);
        fill.gameObject.AddComponent<CyberFrame>().Configure(0f, 0f, CyberMenuBuilder.Cyan, CyberMenuBuilder.Cyan);

        TMP_Text caption = CyberMenuBuilder.NewText("CY_PurgeCaption", monitor, "ALL HOSTILE SIGNALS CLEARED", CyberMenuBuilder.regular, 14f, CyberMenuBuilder.TextMuted, TextAlignmentOptions.MidlineLeft);
        caption.characterSpacing = 6f;
        CyberMenuBuilder.AnchorTopLeft(caption.rectTransform, 22f, 104f, 576f, 26f);

        monitor.gameObject.AddComponent<CyberPurgeMeter>().Configure(fill, readout);
    }

    // Buttons are created once with a plain label, then restyled by StyleButton like the other menus
    private static Button FindOrCreateButton(Transform list, string buttonName, UnityAction onClick)
    {
        Transform target = list.Find(buttonName);
        if (target == null)
        {
            RectTransform rect = CyberMenuBuilder.NewRect(buttonName, list);
            rect.gameObject.AddComponent<Image>();
            rect.gameObject.AddComponent<Button>();
            CyberMenuBuilder.NewText("Text (TMP)", rect, buttonName, CyberMenuBuilder.bold, 24f, CyberMenuBuilder.TextBright, TextAlignmentOptions.MidlineLeft);
            target = rect;
        }

        Button button = target.GetComponent<Button>();
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        }
        UnityEventTools.AddPersistentListener(button.onClick, onClick);
        return button;
    }
}
