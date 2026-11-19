using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Restyles the existing objects in NEW_MainMenu. Button events, panels and scripts are kept.
// Safe to run again: everything it generates is named CY_ and gets rebuilt each time.
public static class CyberMenuBuilder
{
    private const string ScenePath = "Assets/Scenes/NEW_MainMenu.unity";
    private const string BackupPath = "Assets/Scenes/NEW_MainMenu_Backup.unity";
    private const string TitleMaterialPath = "Assets/Scripts/MainMenuScripts/CyberTitle.mat";
    private const string FontFolder = "Assets/TextMesh Pro/Fonts/";
    private const string GeneratedPrefix = "CY_";

    internal const float Left = 110f;
    private const float WindowWidth = 680f;
    internal const float ContentLeft = Left + 40f;
    internal const float ContentWidth = WindowWidth - 80f;
    private const float BackRowY = 836f;

    internal static readonly Color Background = Hex("070A12");
    internal static readonly Color Surface = Hex("0B1220");
    internal static readonly Color SurfaceRaised = Hex("13203A");
    internal static readonly Color Cyan = Hex("22E6FF");
    internal static readonly Color Magenta = Hex("FF2A6D");
    internal static readonly Color TextBright = Hex("E6FBFF");
    internal static readonly Color TextMuted = Hex("8FB3C4");

    internal static TMP_FontAsset black;
    internal static TMP_FontAsset bold;
    internal static TMP_FontAsset regular;

    [MenuItem("Tools/Cyberlite/Build Cyber Main Menu")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Stop Play Mode before building the menu.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (!LoadFonts()) return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BackupPath) == null)
        {
            AssetDatabase.CopyAsset(ScenePath, BackupPath);
        }

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject canvasObject = GameObject.Find("MainMenuOverview");
        MainMenu menu = Object.FindFirstObjectByType<MainMenu>();
        if (canvasObject == null || menu == null)
        {
            Debug.LogError("NEW_MainMenu is missing MainMenuOverview or the MainMenu script.");
            return;
        }

        Transform canvas = canvasObject.transform;
        RemoveGenerated(canvas);

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.matchWidthOrHeight = 1f; // layout is built around a fixed 1080 height

        BuildBackdrop(canvas);
        BuildMainPanel(canvas, menu);
        BuildOptionsPanel(canvas);
        BuildSoundPanel(canvas);
        BuildResolutionPanel(canvas);
        BuildControlsPanel(canvas);
        BuildCreditsPanel(canvas);
        BuildOverlay(canvas);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Cyber main menu built. Original scene saved as " + BackupPath);
    }

    internal static bool LoadFonts()
    {
        black = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontFolder + "Orbitron-Black SDF.asset");
        bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontFolder + "Orbitron-Bold SDF.asset");
        regular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontFolder + "Orbitron-Regular SDF.asset");

        if (black != null && bold != null && regular != null) return true;

        Debug.LogError("Could not find the Orbitron SDF fonts in " + FontFolder);
        return false;
    }

    internal static void RemoveGenerated(Transform root)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child != null && child.name.StartsWith(GeneratedPrefix)) Object.DestroyImmediate(child.gameObject);
        }
    }

    // ---------- Screens ----------

    private static void BuildBackdrop(Transform canvas)
    {
        RawImage background = canvas.Find("BackgroundImage(Image)").GetComponent<RawImage>();
        background.texture = null;
        background.color = Background;
        background.raycastTarget = false;
        Stretch(background.rectTransform);

        RectTransform mapRoot = NewRect("CY_SectorMap", canvas);
        mapRoot.SetSiblingIndex(background.transform.GetSiblingIndex() + 1);
        mapRoot.anchorMin = new Vector2(0.47f, 0.09f);
        mapRoot.anchorMax = new Vector2(0.96f, 0.91f);
        mapRoot.offsetMin = Vector2.zero;
        mapRoot.offsetMax = Vector2.zero;

        CyberFrame frame = mapRoot.gameObject.AddComponent<CyberFrame>();
        frame.Configure(30f, 1.5f, new Color(Surface.r, Surface.g, Surface.b, 0.45f), WithAlpha(Cyan, 0.3f));

        RectTransform mapArea = NewRect("CY_Rooms", mapRoot);
        mapArea.anchorMin = Vector2.zero;
        mapArea.anchorMax = Vector2.one;
        mapArea.offsetMin = new Vector2(36f, 66f);
        mapArea.offsetMax = new Vector2(-36f, -66f);
        CyberSectorMap map = mapArea.gameObject.AddComponent<CyberSectorMap>();

        TMP_Text heading = NewText("CY_MapHeading", mapRoot, "SECTOR MAP", bold, 18f, Cyan, TextAlignmentOptions.MidlineLeft);
        heading.characterSpacing = 12f;
        AnchorTopLeft(heading.rectTransform, 36f, 20f, 400f, 32f);

        TMP_Text seed = NewText("CY_MapSeed", mapRoot, "SECTOR SCAN // --------", regular, 16f, TextMuted, TextAlignmentOptions.MidlineRight);
        RectTransform seedRect = seed.rectTransform;
        seedRect.anchorMin = new Vector2(1f, 0f);
        seedRect.anchorMax = new Vector2(1f, 0f);
        seedRect.pivot = new Vector2(1f, 0f);
        seedRect.sizeDelta = new Vector2(460f, 32f);
        seedRect.anchoredPosition = new Vector2(-36f, 20f);

        map.Configure(seed);
    }

    private static void BuildMainPanel(Transform canvas, MainMenu menu)
    {
        Transform panel = canvas.Find("MainMenuPanel");
        panel = PreparePanel(panel);

        TMP_Text title = panel.Find("CyberLite(GameName)").GetComponent<TMP_Text>();
        StyleText(title, "CYBERLITE", black, 84f, TextBright, TextAlignmentOptions.MidlineLeft);
        title.fontSharedMaterial = TitleMaterial();
        AnchorTopLeft(title.rectTransform, Left, 150f, 780f, 130f);

        RectTransform rule = NewRect("CY_TitleRule", panel);
        AnchorTopLeft(rule, Left + 4f, 288f, 150f, 5f);
        rule.gameObject.AddComponent<CyberFrame>().Configure(0f, 0f, Magenta, Magenta);

        Transform buttons = panel.Find("MainMenuButtons");
        buttons = MakeContainer(buttons);

        const float top = 350f;
        const float step = 78f;

        Button start = StyleButton(buttons.Find("StartGame(Button)"), Left, top, 460f, 66f, "START GAME", "01", Cyan, 24f);
        StyleButton(buttons.Find("Options(Button)"), Left, top + step, 460f, 66f, "OPTIONS", "02", Cyan, 24f);
        StyleButton(buttons.Find("Controls (Button)"), Left, top + step * 2f, 460f, 66f, "CONTROLS", "03", Cyan, 24f);
        StyleButton(buttons.Find("Credits(Button)"), Left, top + step * 3f, 460f, 66f, "CREDITS", "04", Cyan, 24f);
        StyleButton(buttons.Find("QuitGame(Button)"), Left, top + step * 4f, 460f, 66f, "QUIT GAME", "05", Magenta, 24f);

        // The scene pointed at StartMap1, which does not exist in MainMenu.cs
        SetClick(start, menu.StartMap);

        TMP_Text footer = NewText("CY_Footer", panel, "VERSION " + PlayerSettings.bundleVersion, regular, 16f, TextMuted, TextAlignmentOptions.MidlineLeft);
        AnchorTopLeft(footer.rectTransform, Left, 960f, 460f, 30f);

        panel.GetComponent<CyberMenuPanel>().Configure(start);
    }

    private static void BuildOptionsPanel(Transform canvas)
    {
        Transform panel = canvas.Find("OptionsPanel");
        panel = PreparePanel(panel);
        BuildWindow(panel, panel.Find("Options(header)").GetComponent<TMP_Text>(), "OPTIONS");

        Transform buttons = panel.Find("ButtonsOptions");
        buttons = MakeContainer(buttons);

        Button sounds = StyleButton(buttons.Find("Sounds(Button)"), ContentLeft, 290f, ContentWidth, 66f, "SOUNDS", "01", Cyan, 24f);
        StyleButton(buttons.Find("Resolution(Button)"), ContentLeft, 368f, ContentWidth, 66f, "RESOLUTION", "02", Cyan, 24f);
        StyleBackButton(buttons.Find("BackToMenu(Button)"), ContentLeft, 220f, "BACK");

        panel.GetComponent<CyberMenuPanel>().Configure(sounds);
    }

    private static void BuildSoundPanel(Transform canvas)
    {
        Transform panel = canvas.Find("SoundPanel");
        panel = PreparePanel(panel);
        BuildWindow(panel, panel.Find("Sounds(Header)").GetComponent<TMP_Text>(), "SOUNDS");

        Transform labels = panel.Find("TextSliders");
        Transform sliders = panel.Find("SoundSliders");
        labels = MakeContainer(labels);
        sliders = MakeContainer(sliders);

        Slider master = StyleSliderRow(labels.Find("MasterText"), sliders.Find("Master(Slider)"), "MASTER", 280f);
        StyleSliderRow(labels.Find("MusicText"), sliders.Find("Music(Slider)"), "MUSIC", 430f);
        StyleSliderRow(labels.Find("SFXText"), sliders.Find("SFX(Slider)"), "SOUND EFFECTS", 580f);

        StyleBackRow(panel.Find("MenuButtons"));
        panel.GetComponent<CyberMenuPanel>().Configure(master);
    }

    private static void BuildResolutionPanel(Transform canvas)
    {
        Transform panel = canvas.Find("ResolutionPanel");
        panel = PreparePanel(panel);
        BuildWindow(panel, panel.Find("Resolution(Header)").GetComponent<TMP_Text>(), "RESOLUTION");

        TMP_Text label = panel.Find("VideoFormatText").GetComponent<TMP_Text>();
        StyleText(label, "VIDEO FORMAT", regular,22f, TextMuted, TextAlignmentOptions.MidlineLeft);
        AnchorTopLeft(label.rectTransform, ContentLeft, 280f, ContentWidth, 36f);

        TMP_Dropdown dropdown = StyleDropdown(panel.Find("Dropdown"));

        StyleBackRow(panel.Find("MenuButtons"));
        panel.GetComponent<CyberMenuPanel>().Configure(dropdown);
    }

    private static void BuildControlsPanel(Transform canvas)
    {
        Transform panel = canvas.Find("ContolsPanel");
        panel = PreparePanel(panel);
        BuildWindow(panel, panel.Find("Controls(Header)").GetComponent<TMP_Text>(), "CONTROLS");

        string[,] rows =
        {
            { "W A S D", "Move" },
            { "L-SHIFT", "Dodge" },
            { "RIGHT CLICK", "Aim weapon" },
            { "LEFT CLICK", "Shoot" }
        };

        string text = "";
        for (int i = 0; i < rows.GetLength(0); i++)
        {
            text += "<color=#22E6FF>" + rows[i, 0] + "</color><pos=280>" + rows[i, 1] + "\n";
        }

        TMP_Text controls = panel.Find("Controlls TEXT").GetComponent<TMP_Text>();
        StyleText(controls, text.TrimEnd(), regular,24f, TextBright, TextAlignmentOptions.TopLeft);
        controls.lineSpacing = 90f;
        AnchorTopLeft(controls.rectTransform, ContentLeft, 290f, ContentWidth, 420f);

        // Controls opens from the main menu, so a single Back button is enough
        Transform row = panel.Find("MenuButtons");
        row = MakeContainer(row);
        row.Find("BackToMainMenu(Button) ").gameObject.SetActive(false);
        Button back = StyleBackButton(row.Find("BackToOptions(Button) "), ContentLeft, 220f, "BACK");

        panel.GetComponent<CyberMenuPanel>().Configure(back);
    }

    private static void BuildCreditsPanel(Transform canvas)
    {
        Transform panel = canvas.Find("Credits");
        panel = PreparePanel(panel);
        BuildWindow(panel, panel.Find("Title").GetComponent<TMP_Text>(), "GAME DEVELOPERS", 38f);

        StyleCredit(panel.Find("3D Assets and Director"), "3D ASSETS & DIRECTOR", "Joakim", 270f);
        StyleCredit(panel.Find("Lead Developer"), "LEAD DEVELOPER", "Fillip", 405f);
        StyleCredit(panel.Find("Programmer and worker"), "PROGRAMMING & SYSTEMS", "Jon G Magnussen", 540f);
        StyleCredit(panel.Find("Specialthanks"), "SPECIAL THANKS // MUSIC COMPOSER", "Hans Jonas Tøfte", 675f);

        Button back = StyleBackButton(panel.Find("BackFromCredits(Button)"), ContentLeft, 220f, "BACK");
        panel.GetComponent<CyberMenuPanel>().Configure(back);
    }

    private static void BuildOverlay(Transform canvas)
    {
        RectTransform overlay = NewRect("CY_ScreenOverlay", canvas);
        Stretch(overlay);
        overlay.gameObject.AddComponent<CyberScreenOverlay>().raycastTarget = false;
        overlay.SetAsLastSibling();
    }

    // ---------- Shared pieces ----------

    internal static Transform PreparePanel(Transform panel)
    {
        Transform container = MakeContainer(panel);
        GameObject panelObject = container.gameObject;

        if (panelObject.GetComponent<CanvasGroup>() == null) panelObject.AddComponent<CanvasGroup>();
        if (panelObject.GetComponent<CyberMenuPanel>() == null) panelObject.AddComponent<CyberMenuPanel>();
        return container;
    }

    internal static void BuildWindow(Transform panel, TMP_Text header, string headerText, float headerSize = 44f)
    {
        RectTransform window = NewRect("CY_Window", panel);
        window.SetAsFirstSibling();
        AnchorTopLeft(window, Left, 110f, WindowWidth, 830f);
        window.gameObject.AddComponent<CyberFrame>().Configure(30f, 2f, WithAlpha(Surface, 0.96f), WithAlpha(Cyan, 0.6f));

        StyleText(header, headerText, bold, headerSize, TextBright, TextAlignmentOptions.MidlineLeft);
        AnchorTopLeft(header.rectTransform, ContentLeft, 150f, ContentWidth, 64f);

        RectTransform rule = NewRect("CY_HeaderRule", panel);
        rule.SetSiblingIndex(1);
        AnchorTopLeft(rule, ContentLeft, 226f, 110f, 4f);
        rule.gameObject.AddComponent<CyberFrame>().Configure(0f, 0f, Magenta, Magenta);
    }

    private static void StyleBackRow(Transform row)
    {
        row = MakeContainer(row);
        StyleBackButton(row.Find("BackToOptions(Button) "), ContentLeft, 220f, "BACK");
        StyleBackButton(row.Find("BackToMainMenu(Button) "), ContentLeft + 240f, ContentWidth - 240f, "MAIN MENU");
    }

    internal static Button StyleBackButton(Transform target, float x, float width, string text)
    {
        return StyleButton(target, x, BackRowY, width, 60f, text, null, Cyan, 20f);
    }

    internal static Button StyleButton(Transform target, float x, float y, float width, float height, string text, string index, Color accent, float fontSize)
    {
        RectTransform rect = (RectTransform)target;
        AnchorTopLeft(rect, x, y, width, height);

        // Invisible, but still catches mouse clicks
        Image hitArea = target.GetComponent<Image>();
        hitArea.sprite = null;
        hitArea.color = Color.clear;
        hitArea.raycastTarget = true;
        hitArea.canvasRenderer.cullTransparentMesh = false;

        Button button = target.GetComponent<Button>();
        button.transition = Selectable.Transition.None;

        RectTransform borderRect = NewRect("CY_Border", target);
        Stretch(borderRect);
        borderRect.SetSiblingIndex(0);
        borderRect.gameObject.AddComponent<CyberFrame>().Configure(14f, 1.5f, WithAlpha(SurfaceRaised, 0.75f), WithAlpha(accent, 0.55f));

        RectTransform fillRect = NewRect("CY_Fill", target);
        Stretch(fillRect);
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.SetSiblingIndex(1);
        fillRect.gameObject.AddComponent<CyberFrame>().Configure(14f, 0f, accent, accent);

        float labelLeft = index != null ? 84f : 24f;
        TMP_Text label = target.GetComponentInChildren<TMP_Text>(true);
        StyleText(label, text, bold, fontSize, TextBright, TextAlignmentOptions.MidlineLeft);
        Stretch(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(labelLeft, 0f);
        label.rectTransform.offsetMax = new Vector2(-16f, 0f);
        label.transform.SetAsLastSibling();

        TMP_Text indexLabel = null;
        if (index != null)
        {
            indexLabel = NewText("CY_Index", target, index, regular, 18f, accent, TextAlignmentOptions.MidlineLeft);
            Stretch(indexLabel.rectTransform);
            indexLabel.rectTransform.offsetMin = new Vector2(26f, 0f);
            indexLabel.rectTransform.offsetMax = new Vector2(-(width - 80f), 0f);
        }

        CyberMenuButton cyberButton = target.GetComponent<CyberMenuButton>();
        if (cyberButton == null) cyberButton = target.gameObject.AddComponent<CyberMenuButton>();
        cyberButton.Configure(fillRect, label, indexLabel, TextBright, Background, accent);

        EditorUtility.SetDirty(target.gameObject);
        return button;
    }

    internal static Slider StyleSliderRow(Transform labelTarget, Transform sliderTarget, string text, float y)
    {
        TMP_Text label = labelTarget.GetComponent<TMP_Text>();
        StyleText(label, text, regular,22f, TextMuted, TextAlignmentOptions.MidlineLeft);
        AnchorTopLeft(label.rectTransform, ContentLeft, y, ContentWidth, 36f);

        Slider slider = sliderTarget.GetComponent<Slider>();
        AnchorTopLeft((RectTransform)sliderTarget, ContentLeft, y + 50f, ContentWidth - 110f, 34f);

        ColorBlock colors = slider.colors;
        colors.normalColor = Cyan;
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = Magenta;
        colors.colorMultiplier = 1f;
        slider.colors = colors;

        Image track = sliderTarget.Find("Background").GetComponent<Image>();
        track.sprite = null;
        track.color = SurfaceRaised;
        RectTransform trackRect = track.rectTransform;
        trackRect.anchorMin = new Vector2(0f, 0.38f);
        trackRect.anchorMax = new Vector2(1f, 0.62f);
        trackRect.offsetMin = Vector2.zero;
        trackRect.offsetMax = Vector2.zero;

        RectTransform fillArea = (RectTransform)sliderTarget.Find("Fill Area");
        fillArea.anchorMin = new Vector2(0f, 0.38f);
        fillArea.anchorMax = new Vector2(1f, 0.62f);
        fillArea.offsetMin = Vector2.zero;
        fillArea.offsetMax = Vector2.zero;

        Image fill = fillArea.Find("Fill").GetComponent<Image>();
        fill.sprite = null;
        fill.color = Cyan;
        fill.rectTransform.sizeDelta = Vector2.zero;

        RectTransform handleArea = (RectTransform)sliderTarget.Find("Handle Slide Area");
        handleArea.offsetMin = new Vector2(6f, 0f);
        handleArea.offsetMax = new Vector2(-6f, 0f);

        Image handle = handleArea.Find("Handle").GetComponent<Image>();
        handle.sprite = null;
        handle.color = Color.white;
        handle.rectTransform.sizeDelta = new Vector2(12f, 0f);

        TMP_Text readout = NewText("CY_Readout", sliderTarget.parent, "50%", bold, 22f, TextBright, TextAlignmentOptions.MidlineRight);
        AnchorTopLeft(readout.rectTransform, ContentLeft + ContentWidth - 96f, y + 48f, 96f, 38f);

        CyberSliderReadout sliderReadout = sliderTarget.GetComponent<CyberSliderReadout>();
        if (sliderReadout == null) sliderReadout = sliderTarget.gameObject.AddComponent<CyberSliderReadout>();
        sliderReadout.Configure(slider, readout);

        return slider;
    }

    internal static TMP_Dropdown StyleDropdown(Transform target)
    {
        TMP_Dropdown dropdown = target.GetComponent<TMP_Dropdown>();
        AnchorTopLeft((RectTransform)target, ContentLeft, 330f, ContentWidth, 62f);

        Image box = target.GetComponent<Image>();
        box.sprite = null;
        box.color = SurfaceRaised;

        ColorBlock colors = dropdown.colors;
        colors.normalColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = Cyan;
        dropdown.colors = colors;

        RectTransform border = NewRect("CY_Border", target);
        Stretch(border);
        border.SetSiblingIndex(0);
        border.gameObject.AddComponent<CyberFrame>().Configure(0f, 1.5f, Color.clear, WithAlpha(Cyan, 0.6f));

        TMP_Text caption = target.Find("Label").GetComponent<TMP_Text>();
        StyleText(caption, caption.text, regular,22f, TextBright, TextAlignmentOptions.MidlineLeft);
        Stretch(caption.rectTransform);
        caption.rectTransform.offsetMin = new Vector2(24f, 0f);
        caption.rectTransform.offsetMax = new Vector2(-60f, 0f);

        Image arrow = target.Find("Arrow").GetComponent<Image>();
        arrow.color = Cyan;
        arrow.rectTransform.sizeDelta = new Vector2(28f, 28f);
        arrow.rectTransform.anchoredPosition = new Vector2(-30f, 0f);

        RectTransform template = (RectTransform)target.Find("Template");
        template.sizeDelta = new Vector2(0f, 112f);
        template.anchoredPosition = new Vector2(0f, -4f);
        Image templateImage = template.GetComponent<Image>();
        templateImage.sprite = null;
        templateImage.color = Surface;

        Image viewport = template.Find("Viewport").GetComponent<Image>();
        viewport.sprite = null;
        RectTransform viewportRect = viewport.rectTransform;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;

        Transform content = template.Find("Viewport/Content");
        ((RectTransform)content).sizeDelta = new Vector2(0f, 56f);

        Transform item = content.Find("Item");
        ((RectTransform)item).sizeDelta = new Vector2(0f, 56f);

        Toggle toggle = item.GetComponent<Toggle>();
        ColorBlock itemColors = toggle.colors;
        itemColors.normalColor = Surface;
        itemColors.highlightedColor = SurfaceRaised;
        itemColors.selectedColor = SurfaceRaised;
        itemColors.pressedColor = Cyan;
        toggle.colors = itemColors;

        Image itemBackground = item.Find("Item Background").GetComponent<Image>();
        itemBackground.sprite = null;
        itemBackground.color = Color.white;

        Image checkmark = item.Find("Item Checkmark").GetComponent<Image>();
        checkmark.color = Cyan;
        checkmark.rectTransform.anchoredPosition = new Vector2(24f, 0f);

        TMP_Text itemLabel = item.Find("Item Label").GetComponent<TMP_Text>();
        StyleText(itemLabel, itemLabel.text, regular,20f, TextBright, TextAlignmentOptions.MidlineLeft);
        Stretch(itemLabel.rectTransform);
        itemLabel.rectTransform.offsetMin = new Vector2(50f, 0f);
        itemLabel.rectTransform.offsetMax = new Vector2(-16f, 0f);

        // Two options always fit, so the list never needs its scrollbar
        ScrollRect scroll = template.GetComponent<ScrollRect>();
        scroll.verticalScrollbar = null;
        template.Find("Scrollbar").gameObject.SetActive(false);

        return dropdown;
    }

    private static void StyleCredit(Transform target, string role, string person, float y)
    {
        GlitchTitle glitch = target.GetComponent<GlitchTitle>();
        if (glitch != null) Object.DestroyImmediate(glitch);

        string text = "<size=17><color=#22E6FF>" + role + "</color></size>\n" + person;
        TMP_Text credit = target.GetComponent<TMP_Text>();
        StyleText(credit, text, regular,32f, TextBright, TextAlignmentOptions.TopLeft);
        credit.lineSpacing = 30f;
        AnchorTopLeft(credit.rectTransform, ContentLeft, y, ContentWidth, 120f);
    }

    private static void SetClick(Button button, UnityAction action)
    {
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        }

        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    internal static Material TitleMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(TitleMaterialPath);
        if (material == null)
        {
            material = new Material(black.material);
            AssetDatabase.CreateAsset(material, TitleMaterialPath);
        }

        material.EnableKeyword("UNDERLAY_ON");
        material.SetColor("_UnderlayColor", WithAlpha(Magenta, 0.9f));
        material.SetFloat("_UnderlayOffsetX", 0.45f);
        material.SetFloat("_UnderlayOffsetY", -0.3f);
        material.SetFloat("_UnderlayDilate", 0f);
        material.SetFloat("_UnderlaySoftness", 0f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    internal static void StyleText(TMP_Text text, string content, TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment)
    {
        text.textStyle = TMP_Style.NormalStyle; // the old headers used a centered text style
        text.font = font;
        text.fontSharedMaterial = font.material;
        text.text = content;
        text.fontSize = size;
        text.enableAutoSizing = false;
        text.fontStyle = FontStyles.Normal;
        text.color = color;
        text.enableVertexGradient = false;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.characterSpacing = 0f;
        text.lineSpacing = 0f;
        text.paragraphSpacing = 0f;
        text.margin = Vector4.zero;
        text.raycastTarget = false;
        EditorUtility.SetDirty(text);
    }

    internal static TMP_Text NewText(string name, Transform parent, string content, TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment)
    {
        RectTransform rect = NewRect(name, parent);
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        StyleText(text, content, font, size, color, alignment);
        return text;
    }

    internal static RectTransform NewRect(string name, Transform parent)
    {
        GameObject created = new GameObject(name, typeof(RectTransform));
        created.layer = LayerMask.NameToLayer("UI");
        created.transform.SetParent(parent, false);
        return (RectTransform)created.transform;
    }

    // Several panels in the scene use a plain Transform, which cannot be laid out on a canvas
    // Adding a RectTransform destroys the old Transform, so callers must use the returned one
    internal static Transform MakeContainer(Transform target)
    {
        RectTransform rect = target as RectTransform;
        if (rect == null) rect = target.gameObject.AddComponent<RectTransform>();
        Stretch(rect);
        return rect;
    }

    internal static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition3D = Vector3.zero;
        rect.sizeDelta = Vector2.zero;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
    }

    // Positions a rect using 1920x1080 coordinates measured from the top left of the screen
    internal static void AnchorTopLeft(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition3D = new Vector3(x, -y, 0f);
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
    }

    internal static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }
}
