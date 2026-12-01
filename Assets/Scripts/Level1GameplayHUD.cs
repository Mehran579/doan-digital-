using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Compact gameplay status, poison guidance, and support ability readiness HUD.</summary>
public sealed class Level1GameplayHUD : MonoBehaviour
{
    sealed class AbilityCard
    {
        public string key;
        public Image cooldownMask;
        public TMP_Text cooldownText;
        public TMP_Text stateText;
    }

    public static Level1GameplayHUD Instance { get; private set; }

    [SerializeField] PlayerSurvivalHealth health;
    Canvas canvas;
    TMP_Text dayNightText;
    Image dayNightBackground;
    TMP_Text poisonToastText;
    GameObject poisonToast;
    Coroutine poisonToastRoutine;
    AbilityCard nurseCard;
    bool poisonExplanationShown;
    bool initialized;

    static readonly Color HudPanel = new(0.025f, 0.04f, 0.055f, 0.88f);
    static readonly Color ReadyGreen = new(0.36f, 0.85f, 0.55f, 1f);
    static readonly Color WarningAmber = new(1f, 0.68f, 0.22f, 1f);
    static readonly Color NightBlue = new(0.36f, 0.54f, 0.9f, 1f);

    public void Initialize(PlayerSurvivalHealth playerHealth)
    {
        if (initialized)
            return;

        initialized = true;
        Instance = this;
        health = playerHealth;
        canvas = GetComponent<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("Level1GameplayHUD needs the gameplay HUD Canvas.", this);
            return;
        }

        CreateDayNightStatus();
        CreateSupportAbilityPanel();
        CreatePoisonToast();

        if (health != null)
        {
            health.OnPoisoned += HandlePoisoned;
            if (health.IsPoisoned)
                HandlePoisoned(null);
        }
        SetNightState(false);
        UpdateNurseAbility();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        if (health != null)
            health.OnPoisoned -= HandlePoisoned;
        if (poisonToastRoutine != null)
            StopCoroutine(poisonToastRoutine);
    }

    void Update()
    {
        UpdateNurseAbility();
    }

    public void SetNightState(bool isNight)
    {
        if (dayNightText == null)
            return;

        dayNightText.text = isNight ? "NIGHT  •  ASSIGN SURVIVORS" : "DAYTIME  •  EXPLORE";
        dayNightBackground.color = isNight ? new Color(NightBlue.r, NightBlue.g, NightBlue.b, 0.92f) : HudPanel;
    }

    void CreateDayNightStatus()
    {
        GameObject background = CreateImage("Day Night Status", transform, HudPanel);
        RectTransform rect = background.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -24f);
        rect.sizeDelta = new Vector2(258f, 38f);
        dayNightBackground = background.GetComponent<Image>();
        dayNightText = CreateText("Day Night Label", background.transform, "DAYTIME  •  EXPLORE", 15f, FontStyles.Bold,
            TextAlignmentOptions.Center, Color.white, new Vector2(8f, 0f), new Vector2(-8f, 0f), false, stretch: true);
    }

    void CreateSupportAbilityPanel()
    {
        TMP_Text header = CreateText("Support Ability Header", transform, "SUPPORT ABILITIES", 16f, FontStyles.Bold,
            TextAlignmentOptions.Left, new Color(0.82f, 0.9f, 1f), new Vector2(24f, -320f), new Vector2(360f, 24f), false);
        header.rectTransform.anchorMin = new Vector2(0f, 1f);
        header.rectTransform.anchorMax = new Vector2(0f, 1f);
        header.rectTransform.pivot = new Vector2(0f, 1f);

        nurseCard = CreateAbilityCard("N", "NURSE  •  CURE + HEAL", "Cures poison; heals over time", new Color(0.78f, 0.36f, 0.45f), -346f);
        CreateAbilityCard("B", "BOTANIST  •  TOXIN SCAN", "Marks nearby poisonous bushes", new Color(0.34f, 0.72f, 0.42f), -404f);
        CreateAbilityCard("S", "SCOUT  •  SUPPLY FINDER", "Outlines nearby supplies", new Color(0.9f, 0.68f, 0.24f), -462f);
        CreateAbilityCard("G", "STRONG GUY  •  WOLF BLOCK", "Blocks a wolf strike during fights", new Color(0.34f, 0.58f, 0.82f), -520f);

        TMP_Text hint = CreateText("Ability Hint", transform, "Support abilities activate automatically.", 13f, FontStyles.Normal,
            TextAlignmentOptions.Left, new Color(0.8f, 0.86f, 0.92f), new Vector2(24f, -580f), new Vector2(360f, 20f), false);
        hint.rectTransform.anchorMin = new Vector2(0f, 1f);
        hint.rectTransform.anchorMax = new Vector2(0f, 1f);
        hint.rectTransform.pivot = new Vector2(0f, 1f);
    }

    AbilityCard CreateAbilityCard(string icon, string title, string description, Color accent, float topOffset)
    {
        GameObject row = CreateImage(title, transform, HudPanel);
        PlaceTopLeft(row, new Vector2(360f, 54f), new Vector2(24f, topOffset));

        GameObject iconBox = CreateImage(title + " Icon", row.transform, accent);
        RectTransform iconRect = iconBox.GetComponent<RectTransform>();
        SetTopLeft(iconRect, new Vector2(6f, -6f), new Vector2(40f, 40f));
        CreateText(title + " Initial", iconBox.transform, icon, 20f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white,
            Vector2.zero, Vector2.zero, true, stretch: true);

        TMP_Text titleText = CreateText(title + " Title", row.transform, title, 15f, FontStyles.Bold, TextAlignmentOptions.Left, Color.white,
            new Vector2(58f, -5f), new Vector2(290f, 21f), false);
        titleText.rectTransform.anchorMin = new Vector2(0f, 1f);
        titleText.rectTransform.anchorMax = new Vector2(0f, 1f);
        titleText.rectTransform.pivot = new Vector2(0f, 1f);

        TMP_Text descriptionText = CreateText(title + " Description", row.transform, description, 13f, FontStyles.Normal,
            TextAlignmentOptions.Left, Color.white, new Vector2(58f, -28f), new Vector2(202f, 18f), false);
        descriptionText.rectTransform.anchorMin = new Vector2(0f, 1f);
        descriptionText.rectTransform.anchorMax = new Vector2(0f, 1f);
        descriptionText.rectTransform.pivot = new Vector2(0f, 1f);

        AbilityCard card = new AbilityCard { key = icon };
        if (icon == "N")
        {
            GameObject maskObject = CreateImage("Nurse Cooldown Mask", iconBox.transform, new Color(0f, 0f, 0f, 0.72f));
            RectTransform maskRect = maskObject.GetComponent<RectTransform>();
            maskRect.anchorMin = Vector2.zero;
            maskRect.anchorMax = Vector2.one;
            maskRect.offsetMin = Vector2.zero;
            maskRect.offsetMax = Vector2.zero;
            card.cooldownMask = maskObject.GetComponent<Image>();
            card.cooldownMask.type = Image.Type.Filled;
            card.cooldownMask.fillMethod = Image.FillMethod.Vertical;
            card.cooldownMask.fillOrigin = (int)Image.OriginVertical.Top;
            card.cooldownMask.raycastTarget = false;
            card.cooldownMask.enabled = false;
            card.cooldownText = CreateText("Nurse Cooldown Seconds", maskObject.transform, "", 12f, FontStyles.Bold,
                TextAlignmentOptions.Center, Color.white, Vector2.zero, Vector2.zero, false, stretch: true);
            card.cooldownText.enabled = false;
            card.stateText = CreateText("Nurse Ability State", row.transform, "READY", 11.5f, FontStyles.Bold,
                TextAlignmentOptions.Right, Color.white, new Vector2(-6f, -5f), new Vector2(86f, 19f), false);
            card.stateText.rectTransform.anchorMin = new Vector2(1f, 1f);
            card.stateText.rectTransform.anchorMax = new Vector2(1f, 1f);
            card.stateText.rectTransform.pivot = new Vector2(1f, 1f);
        }

        return card;
    }

    void UpdateNurseAbility()
    {
        if (health == null || nurseCard == null || nurseCard.stateText == null)
            return;

        float duration = Mathf.Max(0.1f, health.NurseTreatmentCooldownDuration);
        float remaining = health.NurseTreatmentCooldownRemaining;
        bool coolingDown = remaining > 0f;
        nurseCard.cooldownMask.enabled = coolingDown;
        nurseCard.cooldownMask.fillAmount = coolingDown ? Mathf.Clamp01(remaining / duration) : 0f;
        nurseCard.cooldownText.enabled = coolingDown;
        nurseCard.cooldownText.text = coolingDown ? Mathf.CeilToInt(remaining).ToString() : string.Empty;

        if (coolingDown)
        {
            nurseCard.stateText.text = health.IsRegeneratingHealth ? "HEALING" : "COOLDOWN";
            nurseCard.stateText.color = WarningAmber;
        }
        else if (health.IsPoisoned)
        {
            nurseCard.stateText.text = "ON THE WAY";
            nurseCard.stateText.color = WarningAmber;
        }
        else
        {
            nurseCard.stateText.text = "READY";
            nurseCard.stateText.color = ReadyGreen;
        }
    }

    void CreatePoisonToast()
    {
        poisonToast = CreateImage("Poison Explanation", transform, new Color(0.18f, 0.06f, 0.075f, 0.96f));
        RectTransform rect = poisonToast.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -92f);
        rect.sizeDelta = new Vector2(640f, 72f);
        poisonToastText = CreateText("Poison Explanation Text", poisonToast.transform, "", 16f, FontStyles.Bold,
            TextAlignmentOptions.Center, Color.white, new Vector2(14f, 8f), new Vector2(-14f, -8f), false, stretch: true);
        poisonToastText.textWrappingMode = TextWrappingModes.Normal;
        poisonToast.SetActive(false);
    }

    void HandlePoisoned(Transform poisonedMember)
    {
        if (poisonExplanationShown || health == null || poisonToastText == null)
            return;

        poisonExplanationShown = true;
        float speedPercent = health.PoisonedSpeedMultiplier * 100f;
        poisonToastText.text = $"POISONED  •  -{health.PoisonDamagePerTick} HP every {health.PoisonDamageInterval:0.#}s; movement speed {speedPercent:0}%. " +
                               $"Lasts up to {health.PoisonDuration:0}s. The Nurse can cure and heal.";
        poisonToast.SetActive(true);
        if (poisonToastRoutine != null)
            StopCoroutine(poisonToastRoutine);
        poisonToastRoutine = StartCoroutine(HidePoisonToast());
    }

    IEnumerator HidePoisonToast()
    {
        yield return new WaitForSecondsRealtime(8f);
        if (poisonToast != null)
            poisonToast.SetActive(false);
        poisonToastRoutine = null;
    }

    GameObject CreateImage(string objectName, Transform parent, Color color)
    {
        GameObject gameObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        gameObject.transform.SetParent(parent, false);
        Image image = gameObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return gameObject;
    }

    TMP_Text CreateText(string objectName, Transform parent, string value, float fontSize, FontStyles fontStyle,
        TextAlignmentOptions alignment, Color color, Vector2 offsetMin, Vector2 offsetMax, bool raycastTarget,
        bool stretch = false)
    {
        GameObject gameObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        gameObject.transform.SetParent(parent, false);
        TMP_Text text = gameObject.GetComponent<TMP_Text>();
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = raycastTarget;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Truncate;
        RectTransform rect = text.rectTransform;
        if (stretch)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
        else
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = offsetMin;
            rect.sizeDelta = offsetMax;
        }
        return text;
    }

    RectTransform PlaceTopLeft(GameObject gameObject, Vector2 size, Vector2 position)
    {
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    void SetTopLeft(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}