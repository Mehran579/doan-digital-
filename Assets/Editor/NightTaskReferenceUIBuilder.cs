using System.IO;
using DoNotStray;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class NightTaskReferenceUIBuilder
{
    const string ScenePath = "Assets/Scenes/NightTaskAssigner.unity";
    const string PrefabPath = "Assets/Prefabs/NightTaskCanvas.prefab";
    const int SlotCount = 6;

    static readonly Color Ink = Hex("#08120D");
    static readonly Color Panel = Hex("#14251B");
    static readonly Color PanelDeep = Hex("#0D1912");
    static readonly Color Edge = Hex("#D6D2B8");
    static readonly Color Moss = Hex("#527B4B");
    static readonly Color Paper = Hex("#E3DFC7");
    static readonly Color Muted = Hex("#A6B49A");
    static readonly Color Orange = Hex("#E98938");

    [MenuItem("Tools/Night Task/Build Reference Assignment UI", false, 0)]
    public static void BuildReferenceUI()
    {
        if (!File.Exists(ScenePath))
        {
            Debug.LogError("NightTaskAssigner scene could not be found: " + ScenePath);
            return;
        }

        Scene originalActiveScene = SceneManager.GetActiveScene();
        Scene authoringScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(authoringScene);

        GameObject canvasObject = null;
        try
        {
            canvasObject = BuildCanvas();
            EnsureDirectory(Path.GetDirectoryName(PrefabPath));
            PrefabUtility.SaveAsPrefabAsset(canvasObject, PrefabPath);
            AssetDatabase.SaveAssets();
            Object.DestroyImmediate(canvasObject);
            Debug.Log("Built the reference-style NightTaskCanvas prefab at " + PrefabPath);
        }
        finally
        {
            if (canvasObject != null)
                Object.DestroyImmediate(canvasObject);
            EditorSceneManager.CloseScene(authoringScene, true);
            if (originalActiveScene.IsValid() && originalActiveScene.isLoaded)
                SceneManager.SetActiveScene(originalActiveScene);
        }
    }

    static GameObject BuildCanvas()
    {
        Sprite panelSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        Sprite buttonSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (font == null)
            font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        GameObject root = new GameObject("NightTaskCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        NightUIManager ui = root.AddComponent<NightUIManager>();
        TaskAssigner assigner = root.AddComponent<TaskAssigner>();
        NightTaskUIBridge bridge = root.AddComponent<NightTaskUIBridge>();

        GameObject assignmentScreen = CreatePanel(root.transform, "AssignmentScreen", Ink,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, panelSprite, true);
        CanvasGroup assignmentScreenGroup = assignmentScreen.AddComponent<CanvasGroup>();
        assignmentScreenGroup.interactable = true;
        assignmentScreenGroup.blocksRaycasts = true;
        ResourceMeter[] resourceMeters = CreateTopBar(assignmentScreen.transform, font, panelSprite);

        Button[] taskButtons = new Button[3];
        TMP_Text[][] slotTexts = new TMP_Text[3][];
        RectTransform[][] slotContainers = new RectTransform[3][];
        string[] taskNames = { "FIREWOOD", "WATER", "FOOD" };
        Color[] taskColors = { Hex("#EE9A48"), Hex("#69B9D6"), Hex("#E76F67") };
        float[] left = { 0.012f, 0.339f, 0.666f };
        float[] right = { 0.334f, 0.661f, 0.988f };

        for (int task = 0; task < 3; task++)
        {
            GameObject taskPanel = CreatePanel(assignmentScreen.transform, taskNames[task] + "TaskPanel", Panel,
                new Vector2(left[task], 0.505f), new Vector2(right[task], 0.91f), Vector2.zero, Vector2.zero, panelSprite, true);
            taskButtons[task] = MakeButton(taskPanel, taskColors[task]);
            taskPanel.AddComponent<NightTaskDropTarget>().Configure(task, assigner);

            CreateText(taskPanel.transform, taskNames[task] + "Title", taskNames[task], 28, FontStyles.Bold,
                taskColors[task], TextAlignmentOptions.MidlineLeft,
                new Vector2(0.05f, 0.83f), new Vector2(0.65f, 0.98f), Vector2.zero, Vector2.zero, font);
            GameObject slotGridObject = CreateEmpty(taskPanel.transform, taskNames[task] + "Slots",
                new Vector2(0.035f, 0.045f), new Vector2(0.965f, 0.80f), Vector2.zero, Vector2.zero);
            GridLayoutGroup grid = slotGridObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(166, 132);
            grid.spacing = new Vector2(12, 12);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.MiddleCenter;

            slotTexts[task] = new TMP_Text[SlotCount];
            slotContainers[task] = new RectTransform[SlotCount];
            for (int slot = 0; slot < SlotCount; slot++)
            {
                GameObject cell = CreatePanel(slotGridObject.transform, taskNames[task] + "Slot_" + slot,
                    PanelDeep, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, panelSprite, true);
                Image cellImage = cell.GetComponent<Image>();
                cellImage.raycastTarget = true;
                cell.AddComponent<NightTaskDropTarget>().Configure(task, assigner);
                slotContainers[task][slot] = cell.GetComponent<RectTransform>();
                Outline outline = cell.AddComponent<Outline>();
                outline.effectColor = new Color(Moss.r, Moss.g, Moss.b, 0.9f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
                slotTexts[task][slot] = CreateText(cell.transform, taskNames[task] + "SlotText_" + slot, "+", 24,
                    FontStyles.Bold, Moss, TextAlignmentOptions.Center,
                    Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-8, -8), font);
            }
        }

        GameObject survivorPanel = CreatePanel(assignmentScreen.transform, "AtCampPanel", Panel,
            new Vector2(0.012f, 0.18f), new Vector2(0.555f, 0.475f), Vector2.zero, Vector2.zero, panelSprite, true);
        survivorPanel.GetComponent<Image>().raycastTarget = true;
        survivorPanel.AddComponent<NightTaskDropTarget>().Configure(-1, assigner);
        CreateText(survivorPanel.transform, "AtCampTitle", "AT CAMP", 24, FontStyles.Bold, Paper, TextAlignmentOptions.MidlineLeft,
            new Vector2(0.025f, 0.80f), new Vector2(0.34f, 0.98f), Vector2.zero, Vector2.zero, font);
        TMP_Text taskSelectionText = CreateText(survivorPanel.transform, "TaskSelectionText", "DRAG A SURVIVOR CARD TO A TASK", 14,
            FontStyles.Bold, Muted, TextAlignmentOptions.MidlineRight,
            new Vector2(0.35f, 0.81f), new Vector2(0.975f, 0.97f), Vector2.zero, Vector2.zero, font);

        GameObject cardGridObject = CreateEmpty(survivorPanel.transform, "SurvivorCards",
            new Vector2(0.018f, 0.045f), new Vector2(0.982f, 0.78f), Vector2.zero, Vector2.zero);
        GridLayoutGroup cardGrid = cardGridObject.AddComponent<GridLayoutGroup>();
        cardGrid.cellSize = new Vector2(152, 190);
        cardGrid.spacing = new Vector2(10, 8);
        cardGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        cardGrid.constraintCount = 6;
        cardGrid.childAlignment = TextAnchor.MiddleCenter;

        Button[] survivorButtons = new Button[SlotCount];
        TMP_Text[] survivorNames = new TMP_Text[SlotCount];
        string[] rosterCardNames = { "Nurse", "Botanist", "Detective", "Scout", "StrongGuy", "TutorialGuy" };
        for (int i = 0; i < SlotCount; i++)
        {
            string cardName = rosterCardNames[i];
            GameObject card = CreatePanel(cardGridObject.transform, "Card_" + cardName, PanelDeep,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, panelSprite, true);
            survivorButtons[i] = MakeButton(card, new Color(1, 1, 1, 0.02f));
            card.AddComponent<SurvivorCardDragHandler>().Configure(i, assigner);

            GameObject portraitSpace = CreatePanel(card.transform, "Portrait_" + cardName, Ink,
                new Vector2(0.12f, 0.18f), new Vector2(0.88f, 0.96f), Vector2.zero, Vector2.zero, panelSprite, true);
            portraitSpace.GetComponent<Image>().raycastTarget = false;
            Outline portraitOutline = portraitSpace.AddComponent<Outline>();
            portraitOutline.effectColor = Edge;
            portraitOutline.effectDistance = new Vector2(2, -2);
            survivorNames[i] = CreateText(card.transform, "SurvivorName_" + cardName, "SURVIVOR", 15,
                FontStyles.Bold, Paper, TextAlignmentOptions.Center,
                new Vector2(0.025f, 0.01f), new Vector2(0.975f, 0.17f), Vector2.zero, Vector2.zero, font);
        }

        GameObject detailsPanel = CreatePanel(assignmentScreen.transform, "SurvivorDetailsPanel", Panel,
            new Vector2(0.565f, 0.18f), new Vector2(0.988f, 0.475f), Vector2.zero, Vector2.zero, panelSprite, true);
        TMP_Text selName = CreateText(detailsPanel.transform, "SelNameText", "SELECT A SURVIVOR", 25,
            FontStyles.Bold, Paper, TextAlignmentOptions.MidlineLeft,
            new Vector2(0.04f, 0.79f), new Vector2(0.56f, 0.97f), Vector2.zero, Vector2.zero, font);
        TMP_Text selStatus = CreateText(detailsPanel.transform, "SelStatusText", "Click a survivor card to see their status and risk.", 18,
            FontStyles.Normal, Muted, TextAlignmentOptions.MidlineLeft,
            new Vector2(0.04f, 0.66f), new Vector2(0.48f, 0.79f), Vector2.zero, Vector2.zero, font);
        TMP_Text selRisk = CreateText(detailsPanel.transform, "SelRiskText", "", 19, FontStyles.Bold, Paper,
            TextAlignmentOptions.MidlineLeft, new Vector2(0.56f, 0.66f), new Vector2(0.96f, 0.79f), Vector2.zero, Vector2.zero, font);

        GameObject radarObject = CreateEmpty(detailsPanel.transform, "SurvivorRadarChart",
            new Vector2(0.035f, 0.035f), new Vector2(0.485f, 0.60f), Vector2.zero, Vector2.zero);
        SurvivorRadarChart radar = radarObject.AddComponent<SurvivorRadarChart>();

        string[] axisNames = { "Luck", "Escape", "Firewood", "Water", "Food" };
        string[] axisValues = { "LUCK", "ESCAPE", "FIREWOOD", "WATER", "FOOD" };
        Vector2[] axisMins =
        {
            new Vector2(0.17f, 0.565f), new Vector2(0.36f, 0.415f), new Vector2(0.36f, 0.225f),
            new Vector2(0.17f, 0.005f), new Vector2(0.005f, 0.415f)
        };
        Vector2[] axisMaxs =
        {
            new Vector2(0.35f, 0.645f), new Vector2(0.535f, 0.495f), new Vector2(0.545f, 0.305f),
            new Vector2(0.35f, 0.065f), new Vector2(0.16f, 0.495f)
        };
        for (int i = 0; i < axisNames.Length; i++)
            CreateText(detailsPanel.transform, "RadarAxis_" + axisNames[i], axisValues[i], 11,
                FontStyles.Bold, Paper, TextAlignmentOptions.Center, axisMins[i], axisMaxs[i], Vector2.zero, Vector2.zero, font);

        string[] profileNames = { "LUCK", "ESCAPE", "FIREWOOD", "WATER", "FOOD" };
        string[] profileDefaults = { "LUCK   --", "ESCAPE   --", "FIREWOOD   --%", "WATER   --%", "FOOD   --%" };
        TMP_Text[] profileValues = new TMP_Text[profileNames.Length];
        for (int i = 0; i < profileNames.Length; i++)
        {
            float top = 0.58f - i * 0.10f;
            profileValues[i] = CreateText(detailsPanel.transform, "Profile_" + profileNames[i], profileDefaults[i], 14,
                FontStyles.Normal, Muted, TextAlignmentOptions.MidlineLeft,
                new Vector2(0.55f, top - 0.09f), new Vector2(0.96f, top), Vector2.zero, Vector2.zero, font);
        }

        GameObject capacityBadge = CreatePanel(detailsPanel.transform, "CapacityBadge", new Color(0.16f, 0.27f, 0.19f, 1f),
            new Vector2(0.55f, 0.015f), new Vector2(0.96f, 0.085f), Vector2.zero, Vector2.zero, panelSprite, true);
        TMP_Text capacityBadgeText = CreateText(capacityBadge.transform, "CapacityBadgeText", "CARRIES UP TO -- ITEMS", 13,
            FontStyles.Bold, Paper, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, font);

        Button startScavenging = CreateButton(assignmentScreen.transform, "BtnStartNight", "START SCAVENGING", Orange,
            Paper, 38, FontStyles.Bold, new Vector2(0.012f, 0.025f), new Vector2(0.555f, 0.16f),
            Vector2.zero, Vector2.zero, buttonSprite, font);

        GameObject reportScreen = CreatePanel(root.transform, "ReportScreen", Color.black,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, panelSprite, false);
        Canvas reportCanvas = reportScreen.AddComponent<Canvas>();
        reportCanvas.overrideSorting = true;
        reportCanvas.sortingOrder = 32001;
        reportScreen.SetActive(false);
        CanvasGroup reportCanvasGroup = reportScreen.AddComponent<CanvasGroup>();
        reportCanvasGroup.alpha = 0f;

        SerializedObject uiObject = new SerializedObject(ui);
        SetObject(uiObject, "nightText", FindText(assignmentScreen.transform, "NightText"));
        SetObject(uiObject, "levelText", FindText(assignmentScreen.transform, "LevelText"));
        SetObject(uiObject, "campWarningText", FindText(assignmentScreen.transform, "CampWarningText"));
        SetObject(uiObject, "firewoodText", FindText(assignmentScreen.transform, "FirewoodText"));
        SetObject(uiObject, "waterText", FindText(assignmentScreen.transform, "WaterText"));
        SetObject(uiObject, "foodText", FindText(assignmentScreen.transform, "FoodText"));
        SetObject(uiObject, "firewoodMeter", resourceMeters[0]);
        SetObject(uiObject, "waterMeter", resourceMeters[1]);
        SetObject(uiObject, "foodMeter", resourceMeters[2]);
        SetObject(uiObject, "taskSelectionText", taskSelectionText);
        SetArray(uiObject, "firewoodSlotTexts", slotTexts[0]);
        SetArray(uiObject, "waterSlotTexts", slotTexts[1]);
        SetArray(uiObject, "foodSlotTexts", slotTexts[2]);
        SetObject(uiObject, "survivorCardTray", cardGridObject.GetComponent<RectTransform>());
        SetArray(uiObject, "firewoodSlotContainers", slotContainers[0]);
        SetArray(uiObject, "waterSlotContainers", slotContainers[1]);
        SetArray(uiObject, "foodSlotContainers", slotContainers[2]);
        SetArray(uiObject, "survivorCardButtons", survivorButtons);
        SetArray(uiObject, "survivorCardNameTexts", survivorNames);
        SetObject(uiObject, "selNameText", selName);
        SetObject(uiObject, "selStatusText", selStatus);
        SetObject(uiObject, "selRiskText", selRisk);
        SetObject(uiObject, "assignmentScreenGroup", assignmentScreenGroup);
        SetObject(uiObject, "survivorRadar", radar);
        SetArray(uiObject, "survivorProfileValues", profileValues);
        SetObject(uiObject, "capacityBadgeText", capacityBadgeText);
        SetObject(uiObject, "assignmentScreen", assignmentScreen);
        SetObject(uiObject, "reportScreen", reportScreen);
        SetObject(uiObject, "reportFadeGroup", reportCanvasGroup);
        uiObject.FindProperty("reportFadeDuration").floatValue = 2.5f;
        uiObject.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject assignerObject = new SerializedObject(assigner);
        assignerObject.FindProperty("beginOnStart").boolValue = false;
        assignerObject.FindProperty("ui").objectReferenceValue = ui;
        assignerObject.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject bridgeObject = new SerializedObject(bridge);
        SetObject(bridgeObject, "btnTaskWood", taskButtons[0]);
        SetObject(bridgeObject, "btnTaskWater", taskButtons[1]);
        SetObject(bridgeObject, "btnTaskFood", taskButtons[2]);
        SetArray(bridgeObject, "btnSurvivors", survivorButtons);
        SetObject(bridgeObject, "btnStartNight", startScavenging);
        SetObject(bridgeObject, "assigner", assigner);
        bridgeObject.ApplyModifiedPropertiesWithoutUndo();

        return root;
    }

    static ResourceMeter[] CreateTopBar(Transform parent, TMP_FontAsset font, Sprite panelSprite)
    {
        Sprite fillSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        GameObject top = CreatePanel(parent, "TopBar", Panel,
            new Vector2(0.012f, 0.93f), new Vector2(0.988f, 0.995f), Vector2.zero, Vector2.zero, panelSprite, true);
        CreateText(top.transform, "NightText", "NIGHT 1", 26, FontStyles.Bold, Paper, TextAlignmentOptions.MidlineLeft,
            new Vector2(0.02f, 0.1f), new Vector2(0.17f, 0.9f), Vector2.zero, Vector2.zero, font);
        CreateText(top.transform, "LevelText", "LEVEL 1", 20, FontStyles.Bold, Muted, TextAlignmentOptions.MidlineLeft,
            new Vector2(0.17f, 0.1f), new Vector2(0.29f, 0.9f), Vector2.zero, Vector2.zero, font);
        CreateText(top.transform, "CampWarningText", "", 15, FontStyles.Bold, Hex("#F49B63"), TextAlignmentOptions.Center,
            new Vector2(0.29f, 0.1f), new Vector2(0.55f, 0.9f), Vector2.zero, Vector2.zero, font);
        CreateText(top.transform, "FirewoodText", "Firewood 3 / need 3", 18, FontStyles.Bold, Hex("#EE9A48"), TextAlignmentOptions.Center,
            new Vector2(0.56f, 0.36f), new Vector2(0.70f, 0.96f), Vector2.zero, Vector2.zero, font);
        CreateText(top.transform, "WaterText", "Water 4 / need 4", 18, FontStyles.Bold, Hex("#69B9D6"), TextAlignmentOptions.Center,
            new Vector2(0.70f, 0.36f), new Vector2(0.84f, 0.96f), Vector2.zero, Vector2.zero, font);
        CreateText(top.transform, "FoodText", "Food 3 / need 4", 18, FontStyles.Bold, Hex("#E76F67"), TextAlignmentOptions.Center,
            new Vector2(0.84f, 0.36f), new Vector2(0.98f, 0.96f), Vector2.zero, Vector2.zero, font);

        return new[]
        {
            CreateResourceMeter(top.transform, "FirewoodMeter", new Vector2(0.56f, 0.08f), new Vector2(0.70f, 0.26f), Hex("#EE9A48"), panelSprite, fillSprite),
            CreateResourceMeter(top.transform, "WaterMeter", new Vector2(0.70f, 0.08f), new Vector2(0.84f, 0.26f), Hex("#69B9D6"), panelSprite, fillSprite),
            CreateResourceMeter(top.transform, "FoodMeter", new Vector2(0.84f, 0.08f), new Vector2(0.98f, 0.26f), Hex("#E76F67"), panelSprite, fillSprite)
        };
    }

    static ResourceMeter CreateResourceMeter(Transform parent, string name, Vector2 min, Vector2 max, Color fillColor, Sprite panelSprite, Sprite fillSprite)
    {
        GameObject track = CreatePanel(parent, name, PanelDeep, min, max, Vector2.zero, Vector2.zero, panelSprite, true);
        Outline outline = track.GetComponent<Outline>();
        if (outline != null)
        {
            outline.effectColor = Moss;
            outline.effectDistance = new Vector2(1, -1);
        }

        GameObject fillObject = CreateEmpty(track.transform, name + "Fill", Vector2.zero, Vector2.one,
            Vector2.zero, new Vector2(-4, -4));
        Image fillImage = fillObject.AddComponent<Image>();
        fillImage.sprite = fillSprite;
        fillImage.color = fillColor;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.fillAmount = 0.3f;
        fillImage.raycastTarget = false;

        GameObject markerObject = CreateEmpty(track.transform, name + "NeedMarker",
            new Vector2(0.25f, 0f), new Vector2(0.25f, 1f), Vector2.zero, new Vector2(2f, 0f));
        Image markerImage = markerObject.AddComponent<Image>();
        markerImage.color = Paper;
        markerImage.raycastTarget = false;

        ResourceMeter meter = track.AddComponent<ResourceMeter>();
        SerializedObject meterObject = new SerializedObject(meter);
        SetObject(meterObject, "fillImage", fillImage);
        SetObject(meterObject, "needMarker", markerObject.GetComponent<RectTransform>());
        meterObject.ApplyModifiedPropertiesWithoutUndo();
        return meter;
    }

    static GameObject CreatePanel(Transform parent, string name, Color color, Vector2 min, Vector2 max,
        Vector2 position, Vector2 size, Sprite sprite, bool outlined)
    {
        GameObject panel = CreateEmpty(parent, name, min, max, position, size);
        Image image = panel.AddComponent<Image>();
        image.color = color;
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = false;
        if (outlined)
        {
            Outline outline = panel.AddComponent<Outline>();
            outline.effectColor = Edge;
            outline.effectDistance = new Vector2(2, -2);
        }
        return panel;
    }

    static Button MakeButton(GameObject target, Color tint)
    {
        Image image = target.GetComponent<Image>();
        image.raycastTarget = true;
        Button button = target.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = tint;
        colors.highlightedColor = new Color(Mathf.Min(tint.r + 0.12f, 1f), Mathf.Min(tint.g + 0.12f, 1f), Mathf.Min(tint.b + 0.12f, 1f), tint.a);
        colors.pressedColor = new Color(tint.r * 0.78f, tint.g * 0.78f, tint.b * 0.78f, tint.a);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;
        return button;
    }

    static Button CreateButton(Transform parent, string name, string label, Color background, Color foreground,
        float fontSize, FontStyles style, Vector2 min, Vector2 max, Vector2 position, Vector2 size,
        Sprite sprite, TMP_FontAsset font)
    {
        GameObject go = CreatePanel(parent, name, background, min, max, position, size, sprite, true);
        Button button = MakeButton(go, background);
        CreateText(go.transform, name + "Label", label, fontSize, style, foreground, TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-12, -8), font);
        return button;
    }

    static GameObject CreateEmpty(Transform parent, string name, Vector2 min, Vector2 max, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return go;
    }

    static TextMeshProUGUI CreateText(Transform parent, string name, string value, float size,
        FontStyles style, Color color, TextAlignmentOptions alignment, Vector2 min, Vector2 max,
        Vector2 position, Vector2 dimensions, TMP_FontAsset font)
    {
        GameObject go = CreateEmpty(parent, name, min, max, position, dimensions);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = color;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    static TMP_Text FindText(Transform root, string name)
    {
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            if (text.name == name)
                return text;
        return null;
    }

    static void SetObject(SerializedObject serialized, string name, Object value)
    {
        SerializedProperty property = serialized.FindProperty(name);
        if (property != null)
            property.objectReferenceValue = value;
    }

    static void SetArray<T>(SerializedObject serialized, string name, T[] values) where T : Object
    {
        SerializedProperty property = serialized.FindProperty(name);
        if (property == null)
            return;
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    static void EnsureDirectory(string path)
    {
        if (!Directory.Exists(path))
            Directory.CreateDirectory(path);
    }

    static Color Hex(string value)
    {
        ColorUtility.TryParseHtmlString(value, out Color color);
        return color;
    }
}
