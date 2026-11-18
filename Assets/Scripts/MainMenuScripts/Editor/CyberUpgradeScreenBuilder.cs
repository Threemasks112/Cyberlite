using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Restyles the level up screen in the open scene to match the main menu and pause menu.
// Button events and scripts are kept. Safe to run again: everything it generates is named CY_ and gets rebuilt each time.
public static class CyberUpgradeScreenBuilder
{
    private const float LayoutWidth = 1400f;
    private const float LayoutHeight = 1080f;
    private const float CardTop = 286f;
    private const float CardWidth = 440f;
    private const float CardHeight = 590f;
    private const float CardGap = 40f;
    private const float CardSide = 30f;
    private const float CardContentWidth = CardWidth - CardSide * 2f;
    private const int SortingOrder = 50;

    [MenuItem("Tools/Cyberlite/Build Cyber Upgrade Screen (Open Scene)")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Stop Play Mode before building the upgrade screen.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!CyberMenuBuilder.LoadFonts()) return;

        Scene scene = SceneManager.GetActiveScene();
        GameMaster gameMaster = Object.FindFirstObjectByType<GameMaster>(FindObjectsInactive.Include);
        if (gameMaster == null || gameMaster.levelUpScreen == null)
        {
            Debug.LogError("The open scene has no GameMaster with a Level Up Screen assigned.");
            return;
        }

        Transform screen = gameMaster.levelUpScreen.transform;
        UpgradeManager manager = screen.GetComponentInChildren<UpgradeManager>(true);
        Button[] cards = screen.GetComponentsInChildren<Button>(true);
        TMP_Text heading = FindHeading(screen);
        if (manager == null || cards.Length != 3 || heading == null)
        {
            Debug.LogError("LevelUpScreen needs an UpgradeManager, a heading text and exactly three buttons.");
            return;
        }

        BackUp(scene);

        // A screen placed inside another canvas is drawn at size zero
        if (screen.parent != null) screen.SetParent(null, false);

        CyberMenuBuilder.RemoveGenerated(screen);
        SetUpCanvas(screen.gameObject);
        BuildBackdrop(screen);

        TMP_Text levelText = BuildHeader(screen, heading);
        CyberUpgradeCard[] builtCards = new CyberUpgradeCard[cards.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            builtCards[i] = BuildCard(cards[i], i);
        }

        LinkNavigation(cards);
        BuildHint(screen);
        BuildOverlay(screen);

        manager.cards = builtCards;
        EditorUtility.SetDirty(manager);

        CyberUpgradeScreen upgradeScreen = screen.GetComponent<CyberUpgradeScreen>();
        if (upgradeScreen == null) upgradeScreen = screen.gameObject.AddComponent<CyberUpgradeScreen>();
        upgradeScreen.Configure(cards, levelText);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Cyber upgrade screen built in " + scene.name + ".");
    }

    private static void BackUp(Scene scene)
    {
        string folder = Path.GetDirectoryName(scene.path).Replace('\\', '/');
        string backupPath = folder + "/" + scene.name + "_BeforeUpgradeScreen.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backupPath) == null)
        {
            AssetDatabase.CopyAsset(scene.path, backupPath);
        }
    }

    private static TMP_Text FindHeading(Transform screen)
    {
        foreach (Transform child in screen)
        {
            TMP_Text text = child.GetComponent<TMP_Text>();
            if (text != null) return text;
        }

        return null;
    }

    private static void SetUpCanvas(GameObject screen)
    {
        screen.GetComponent<Canvas>().sortingOrder = SortingOrder;

        CanvasScaler scaler = screen.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(LayoutWidth + 80f, LayoutHeight);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        if (screen.GetComponent<CanvasGroup>() == null) screen.AddComponent<CanvasGroup>();
    }

    private static void BuildBackdrop(Transform screen)
    {
        RectTransform scrim = CyberMenuBuilder.NewRect("CY_Scrim", screen);
        CyberMenuBuilder.Stretch(scrim);
        scrim.SetAsFirstSibling();
        Color dark = CyberMenuBuilder.WithAlpha(CyberMenuBuilder.Background, 0.9f);
        scrim.gameObject.AddComponent<CyberFrame>().Configure(0f, 0f, dark, dark);
    }

    private static TMP_Text BuildHeader(Transform screen, TMP_Text heading)
    {
        TMP_Text eyebrow = CyberMenuBuilder.NewText("CY_Eyebrow", screen, "LEVEL UP // UPGRADE AVAILABLE", CyberMenuBuilder.regular, 18f, CyberMenuBuilder.Cyan, TextAlignmentOptions.MidlineLeft);
        eyebrow.characterSpacing = 10f;
        Place(eyebrow.rectTransform, 4f, 96f, 900f, 30f);

        CyberMenuBuilder.StyleText(heading, "SYSTEM UPGRADE", CyberMenuBuilder.black, 64f, CyberMenuBuilder.TextBright, TextAlignmentOptions.MidlineLeft);
        heading.fontSharedMaterial = CyberMenuBuilder.TitleMaterial();
        Place(heading.rectTransform, 0f, 128f, 1000f, 96f);

        RectTransform rule = CyberMenuBuilder.NewRect("CY_TitleRule", screen);
        Place(rule, 4f, 236f, 150f, 5f);
        rule.gameObject.AddComponent<CyberFrame>().Configure(0f, 0f, CyberMenuBuilder.Magenta, CyberMenuBuilder.Magenta);

        TMP_Text levelLabel = CyberMenuBuilder.NewText("CY_LevelLabel", screen, "LEVEL", CyberMenuBuilder.regular, 18f, CyberMenuBuilder.TextMuted, TextAlignmentOptions.MidlineRight);
        levelLabel.characterSpacing = 10f;
        Place(levelLabel.rectTransform, LayoutWidth - 300f, 96f, 300f, 30f);

        TMP_Text levelText = CyberMenuBuilder.NewText("CY_LevelValue", screen, "02", CyberMenuBuilder.black, 72f, CyberMenuBuilder.Cyan, TextAlignmentOptions.MidlineRight);
        Place(levelText.rectTransform, LayoutWidth - 300f, 128f, 300f, 96f);
        return levelText;
    }

    private static CyberUpgradeCard BuildCard(Button button, int index)
    {
        Transform card = button.transform;
        Place((RectTransform)card, (CardWidth + CardGap) * index, CardTop, CardWidth, CardHeight);

        // Invisible, but still catches mouse clicks
        Image hitArea = card.GetComponent<Image>();
        hitArea.sprite = null;
        hitArea.color = Color.clear;
        hitArea.raycastTarget = true;
        hitArea.canvasRenderer.cullTransparentMesh = false;
        button.transition = Selectable.Transition.None;

        if (card.GetComponent<CanvasGroup>() == null) card.gameObject.AddComponent<CanvasGroup>();

        CyberUpgradeCardParts parts = new CyberUpgradeCardParts();

        Frame("CY_Base", card, 30f, 0f, CyberMenuBuilder.WithAlpha(CyberMenuBuilder.Surface, 0.97f), Color.clear);
        parts.outline = Frame("CY_Outline", card, 30f, 1.5f, Color.clear, Color.white);
        parts.activeOutline = Frame("CY_ActiveOutline", card, 30f, 3f, Color.clear, Color.white);

        RectTransform topBar = CyberMenuBuilder.NewRect("CY_TopBar", card);
        CyberMenuBuilder.AnchorTopLeft(topBar, CardSide, 0f, 120f, 5f);
        CyberFrame topBarFrame = topBar.gameObject.AddComponent<CyberFrame>();
        topBarFrame.Configure(0f, 0f, Color.white, Color.white);
        parts.topBar = topBarFrame;

        TMP_Text number = CardText("CY_Index", card, (index + 1).ToString("00"), CyberMenuBuilder.regular, 20f, CyberMenuBuilder.TextMuted, TextAlignmentOptions.MidlineLeft, 30f, 34f);
        number.rectTransform.sizeDelta = new Vector2(80f, 34f);

        parts.category = CardText("CY_Category", card, "WEAPON", CyberMenuBuilder.bold, 16f, CyberMenuBuilder.Cyan, TextAlignmentOptions.MidlineRight, 30f, 34f);
        parts.category.characterSpacing = 8f;

        parts.effect = CardText("CY_Effect", card, "+5", CyberMenuBuilder.black, 88f, CyberMenuBuilder.Cyan, TextAlignmentOptions.MidlineLeft, 82f, 116f);

        parts.title = card.GetComponentInChildren<TMP_Text>(true);
        CyberMenuBuilder.StyleText(parts.title, "UPGRADE", CyberMenuBuilder.bold, 29f, CyberMenuBuilder.TextBright, TextAlignmentOptions.MidlineLeft);
        CyberMenuBuilder.AnchorTopLeft(parts.title.rectTransform, CardSide, 212f, CardContentWidth, 44f);

        parts.description = CardText("CY_Description", card, "", CyberMenuBuilder.regular, 19f, CyberMenuBuilder.TextMuted, TextAlignmentOptions.TopLeft, 266f, 92f);
        parts.description.textWrappingMode = TextWrappingModes.Normal;
        parts.description.lineSpacing = 12f;

        RectTransform divider = CyberMenuBuilder.NewRect("CY_Divider", card);
        CyberMenuBuilder.AnchorTopLeft(divider, CardSide, 376f, CardContentWidth, 1.5f);
        Color dividerColor = CyberMenuBuilder.WithAlpha(CyberMenuBuilder.TextMuted, 0.3f);
        divider.gameObject.AddComponent<CyberFrame>().Configure(0f, 0f, dividerColor, dividerColor);

        parts.statName = CardText("CY_StatName", card, "STAT", CyberMenuBuilder.regular, 16f, CyberMenuBuilder.TextMuted, TextAlignmentOptions.MidlineLeft, 392f, 28f);
        parts.statValue = CardText("CY_StatValue", card, "0  >  0", CyberMenuBuilder.bold, 28f, CyberMenuBuilder.TextBright, TextAlignmentOptions.MidlineLeft, 422f, 50f);

        RectTransform install = CyberMenuBuilder.NewRect("CY_Install", card);
        CyberMenuBuilder.AnchorTopLeft(install, CardSide, 496f, CardContentWidth, 64f);
        install.gameObject.AddComponent<CyberFrame>().Configure(14f, 0f, CyberMenuBuilder.SurfaceRaised, CyberMenuBuilder.SurfaceRaised);

        RectTransform fill = CyberMenuBuilder.NewRect("CY_InstallFill", install);
        CyberMenuBuilder.Stretch(fill);
        fill.anchorMax = new Vector2(0f, 1f);
        CyberFrame fillFrame = fill.gameObject.AddComponent<CyberFrame>();
        fillFrame.Configure(14f, 0f, Color.white, Color.white);
        parts.installFill = fillFrame;

        parts.installText = CyberMenuBuilder.NewText("CY_InstallText", install, "INSTALL", CyberMenuBuilder.bold, 22f, CyberMenuBuilder.TextBright, TextAlignmentOptions.Center);
        parts.installText.characterSpacing = 10f;
        CyberMenuBuilder.Stretch(parts.installText.rectTransform);

        parts.title.transform.SetAsLastSibling();

        CyberUpgradeCard upgradeCard = card.GetComponent<CyberUpgradeCard>();
        if (upgradeCard == null) upgradeCard = card.gameObject.AddComponent<CyberUpgradeCard>();
        upgradeCard.Configure(parts, 0.08f * index);
        EditorUtility.SetDirty(upgradeCard);
        return upgradeCard;
    }

    private static CyberFrame Frame(string name, Transform parent, float chamfer, float border, Color fill, Color line)
    {
        RectTransform rect = CyberMenuBuilder.NewRect(name, parent);
        CyberMenuBuilder.Stretch(rect);
        CyberFrame frame = rect.gameObject.AddComponent<CyberFrame>();
        frame.Configure(chamfer, border, fill, line);
        return frame;
    }

    private static TMP_Text CardText(string name, Transform card, string content, TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment, float y, float height)
    {
        TMP_Text text = CyberMenuBuilder.NewText(name, card, content, font, size, color, alignment);
        CyberMenuBuilder.AnchorTopLeft(text.rectTransform, CardSide, y, CardContentWidth, height);
        return text;
    }

    // Left and right move between the cards and wrap around at the ends
    private static void LinkNavigation(Button[] cards)
    {
        for (int i = 0; i < cards.Length; i++)
        {
            Navigation navigation = new Navigation();
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnLeft = cards[(i + cards.Length - 1) % cards.Length];
            navigation.selectOnRight = cards[(i + 1) % cards.Length];
            cards[i].navigation = navigation;
            EditorUtility.SetDirty(cards[i]);
        }
    }

    private static void BuildHint(Transform screen)
    {
        TMP_Text hint = CyberMenuBuilder.NewText("CY_Hint", screen, "CLICK A CARD  //  PRESS 1, 2 OR 3  //  ARROW KEYS AND ENTER", CyberMenuBuilder.regular, 16f, CyberMenuBuilder.TextMuted, TextAlignmentOptions.MidlineLeft);
        Place(hint.rectTransform, 4f, 918f, LayoutWidth, 30f);
    }

    private static void BuildOverlay(Transform screen)
    {
        RectTransform overlay = CyberMenuBuilder.NewRect("CY_ScreenOverlay", screen);
        CyberMenuBuilder.Stretch(overlay);
        overlay.gameObject.AddComponent<CyberScreenOverlay>().raycastTarget = false;
        overlay.SetAsLastSibling();
    }

    // Positions a rect in a centered 1400x1080 layout, measured from that layout's top left corner
    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition3D = new Vector3(x - LayoutWidth * 0.5f, LayoutHeight * 0.5f - y, 0f);
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
    }
}
