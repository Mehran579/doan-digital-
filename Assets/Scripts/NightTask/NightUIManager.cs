// Do Not Stray: night assignment UI. Needs Unity + TextMeshPro. Put on one GameObject,
// drag your TMP text objects into the slots in the Inspector. Empty slots are skipped.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DoNotStray
{
    public class NightUIManager : MonoBehaviour
    {
        const int NightCanvasSortingOrder = 32000;
        const int FadeCanvasSortingOrder = 32001;
        const int ReportDialogueSortingOrder = 32002;
        [Header("Top bar")]
        [SerializeField] TMP_Text nightText;
        [SerializeField] TMP_Text levelText;
        [SerializeField] TMP_Text campWarningText;

        [Header("Inventory (stock / max / need)")]
        [SerializeField] TMP_Text firewoodText;
        [SerializeField] TMP_Text waterText;
        [SerializeField] TMP_Text foodText;
        [SerializeField] ResourceMeter firewoodMeter;
        [SerializeField] ResourceMeter waterMeter;
        [SerializeField] ResourceMeter foodMeter;

        [Header("Selected survivor")]
        [SerializeField] TMP_Text selNameText;
        [SerializeField] TMP_Text selStatusText;
        [SerializeField] TMP_Text selRiskText;
        [SerializeField] SurvivorRadarChart survivorRadar;
        [SerializeField] TMP_Text[] survivorProfileValues;
        [SerializeField] TMP_Text capacityBadgeText;

        [Header("Assignments")]
        [SerializeField] TMP_Text assignmentsText;
        [SerializeField] TMP_Text taskSelectionText;
        [SerializeField] TMP_Text[] firewoodSlotTexts;
        [SerializeField] TMP_Text[] waterSlotTexts;
        [SerializeField] TMP_Text[] foodSlotTexts;
        [SerializeField] RectTransform survivorCardTray;
        [SerializeField] RectTransform[] firewoodSlotContainers;
        [SerializeField] RectTransform[] waterSlotContainers;
        [SerializeField] RectTransform[] foodSlotContainers;

        [Header("Survivor Cards")]
        [SerializeField] Button[] survivorCardButtons;
        [SerializeField] TMP_Text[] survivorCardNameTexts;

        [Header("Plan preview")]
        [SerializeField] TMP_Text planSafeText;
        [SerializeField] TMP_Text planTakenText;
        [SerializeField] TMP_Text planFirewoodText;
        [SerializeField] TMP_Text planWaterText;
        [SerializeField] TMP_Text planFoodText;

        [Header("Morning report")]
        [SerializeField] TMP_Text morningReportText;
        [SerializeField] GameObject assignmentScreen;
        [SerializeField] CanvasGroup assignmentScreenGroup;
        [SerializeField] GameObject reportScreen;
        [SerializeField] CanvasGroup reportFadeGroup;
        [SerializeField, Min(0f)] float reportFadeDuration = 2.5f;

        [Header("Options")]
        [SerializeField] bool showPercent = true;   // false = only Low / Medium / High / Critical

        Config cfg; Inventory inv; List<Survivor> team;
        Coroutine reportFadeRoutine;
        readonly List<string> morningReportLines = new List<string>();
        int previousDialogueCanvasOrder;
        bool changedDialogueCanvasOrder;
        int previousAssignmentDialogueCanvasOrder;
        bool changedAssignmentDialogueCanvasOrder;
        bool assignmentInputLocked;
        bool assignmentWasInteractable;
        bool assignmentWasBlockingRaycasts;

        void Awake()
        {
            var texts = GetComponentsInChildren<TMP_Text>(true).ToList();
            if (nightText == null) nightText = FindText(texts, "NightText");
            if (levelText == null) levelText = FindText(texts, "LevelText");
            if (campWarningText == null) campWarningText = FindText(texts, "CampWarningText");
            if (firewoodText == null) firewoodText = FindText(texts, "FirewoodText");
            if (waterText == null) waterText = FindText(texts, "WaterText");
            if (foodText == null) foodText = FindText(texts, "FoodText");
            if (selNameText == null) selNameText = FindText(texts, "SelNameText");
            if (selStatusText == null) selStatusText = FindText(texts, "SelStatusText");
            if (selRiskText == null) selRiskText = FindText(texts, "SelRiskText");
            if (assignmentsText == null) assignmentsText = FindText(texts, "AssignmentsText");
            if (morningReportText == null) morningReportText = FindText(texts, "MorningReportText");
            if (taskSelectionText == null) taskSelectionText = FindText(texts, "TaskSelectionText");
            if (assignmentScreen == null)
            {
                Transform screen = transform.Find("AssignmentScreen");
                if (screen != null) assignmentScreen = screen.gameObject;
            }
            if (assignmentScreenGroup == null && assignmentScreen != null)
            {
                assignmentScreenGroup = assignmentScreen.GetComponent<CanvasGroup>();
                if (assignmentScreenGroup == null)
                    assignmentScreenGroup = assignmentScreen.AddComponent<CanvasGroup>();
            }
            if (reportScreen == null)
            {
                Transform screen = transform.Find("ReportScreen");
                if (screen != null) reportScreen = screen.gameObject;
            }
            if (reportFadeGroup == null && reportScreen != null)
                reportFadeGroup = reportScreen.GetComponent<CanvasGroup>();
            if (planSafeText == null) planSafeText = FindText(texts, "PlanSafeText");
            if (planTakenText == null) planTakenText = FindText(texts, "PlanTakenText");
            if (planFirewoodText == null) planFirewoodText = FindText(texts, "PlanFirewoodText");
            if (planWaterText == null) planWaterText = FindText(texts, "PlanWaterText");
            if (planFoodText == null) planFoodText = FindText(texts, "PlanFoodText");
        }

        void OnEnable()
        {
            DialogueManager.OnDialogueStarted += LockAssignmentScreenForDialogue;
            DialogueManager.OnDialogueEnded += UnlockAssignmentScreenAfterDialogue;
            if (DialogueManager.Instance != null && DialogueManager.Instance.IsActive)
                LockAssignmentScreenForDialogue();
        }

        void OnDisable()
        {
            DialogueManager.OnDialogueStarted -= LockAssignmentScreenForDialogue;
            DialogueManager.OnDialogueEnded -= UnlockAssignmentScreenAfterDialogue;
            UnlockAssignmentScreenAfterDialogue();
        }

        void LockAssignmentScreenForDialogue()
        {
            if (assignmentScreenGroup != null)
            {
                if (!assignmentInputLocked)
                {
                    assignmentWasInteractable = assignmentScreenGroup.interactable;
                    assignmentWasBlockingRaycasts = assignmentScreenGroup.blocksRaycasts;
                }
                assignmentInputLocked = true;
                assignmentScreenGroup.interactable = false;
                assignmentScreenGroup.blocksRaycasts = false;
            }

            DialogueManager dialogueManager = DialogueManager.Instance;
            if (dialogueManager != null && !changedAssignmentDialogueCanvasOrder)
            {
                previousAssignmentDialogueCanvasOrder = dialogueManager.CanvasSortingOrder;
                changedAssignmentDialogueCanvasOrder = true;
                dialogueManager.SetCanvasSortingOrder(ReportDialogueSortingOrder);
            }
        }

        void UnlockAssignmentScreenAfterDialogue()
        {
            if (assignmentInputLocked && assignmentScreenGroup != null)
            {
                assignmentScreenGroup.interactable = assignmentWasInteractable;
                assignmentScreenGroup.blocksRaycasts = assignmentWasBlockingRaycasts;
            }
            assignmentInputLocked = false;

            if (changedAssignmentDialogueCanvasOrder && DialogueManager.Instance != null)
            {
                DialogueManager.Instance.SetCanvasSortingOrder(previousAssignmentDialogueCanvasOrder);
                changedAssignmentDialogueCanvasOrder = false;
            }
        }

        static TMP_Text FindText(List<TMP_Text> texts, string name)
        {
            return texts.FirstOrDefault(t => t.name == name);
        }

        // Call once when the level starts
        public void Init(Config config, Inventory inventory, List<Survivor> survivors)
        {
            cfg = config; inv = inventory; team = survivors;
            RefreshSurvivorCards();
        }

        // ---------- top bar ----------
        public void SetHeader(int night, int level)
        {
            ShowAssignmentScreen();
            Set(nightText, "Night " + night);
            Set(levelText, "Level " + level);
        }

        public void SetTaskSelection(Resource task)
        {
            Set(taskSelectionText, "Assigned to: " + task);
        }

        public void ClearTaskSelection()
        {
            Set(taskSelectionText, "DRAG A SURVIVOR CARD TO A TASK");
        }

        // ---------- inventory ----------
        public void RefreshInventory(int peopleAlive)
        {
            Set(firewoodText, InvLine("Firewood", Resource.Firewood, peopleAlive));
            Set(waterText, InvLine("Water", Resource.Water, peopleAlive));
            Set(foodText, InvLine("Food", Resource.Food, peopleAlive));
            UpdateResourceMeter(firewoodMeter, Resource.Firewood, peopleAlive);
            UpdateResourceMeter(waterMeter, Resource.Water, peopleAlive);
            UpdateResourceMeter(foodMeter, Resource.Food, peopleAlive);
            bool fire = inv.Stock[Resource.Firewood] >= Inventory.Need(Resource.Firewood, peopleAlive, cfg);
            Set(campWarningText, fire ? "" : Color("Not enough firewood: attacks at night are more likely", "#ff8a5c"));
        }

        void UpdateResourceMeter(ResourceMeter meter, Resource resource, int peopleAlive)
        {
            if (meter == null || inv == null || cfg == null)
                return;
            meter.SetValues(inv.Stock[resource], inv.Max[resource], Inventory.Need(resource, peopleAlive, cfg));
        }

        string InvLine(string label, Resource r, int peopleAlive)
        {
            int stock = inv.Stock[r], need = Inventory.Need(r, peopleAlive, cfg);
            string line = label + "  " + stock + " / " + inv.Max[r] + "   need " + need;
            return stock >= need ? line : Color(line, "#ff8a5c");
        }

        // ---------- survivor details (call when the player clicks a survivor) ----------
        public void ShowSurvivor(Survivor s, List<Party> parties, int nightsInLevel)
        {
            Set(selNameText, s.Name);
            Set(selStatusText, s.Status + (s.Hurt ? ", hurt" : ""));

            float[] findValues = new float[3];
            int findIndex = 0;
            foreach (Resource r in System.Enum.GetValues(typeof(Resource)))
            {
                var solo = new Party { Task = r, Members = { s } };
                if (findIndex < findValues.Length)
                    findValues[findIndex++] = (float)Formulas.FindChance(s, solo, cfg);
            }

            if (survivorRadar != null)
                survivorRadar.SetValues((float)s.TodayLuck, (float)s.Escape, findValues[0], findValues[1], findValues[2]);
            SetProfileValue(0, "LUCK", s.TodayLuck.ToString("0") + "   <size=85%>(base " + s.BaseLuck.ToString("0") + ")</size>");
            SetProfileValue(1, "ESCAPE", s.Escape.ToString("0"));
            SetProfileValue(2, "FIREWOOD", (findValues[0] * 100f).ToString("0") + "%");
            SetProfileValue(3, "WATER", (findValues[1] * 100f).ToString("0") + "%");
            SetProfileValue(4, "FOOD", (findValues[2] * 100f).ToString("0") + "%");
            Set(capacityBadgeText, "CARRIES UP TO " + s.Capacity + " ITEMS");

            // One risk number: their current assignment, or going alone if not assigned yet
            var current = parties.FirstOrDefault(p => p.Members.Contains(s))
                          ?? new Party { Members = { s } };
            Set(selRiskText, "Risk: " + Risk(Formulas.KidnapChance(s, current, nightsInLevel, cfg)));

        }

        void SetProfileValue(int index, string label, string value)
        {
            if (survivorProfileValues == null || index >= survivorProfileValues.Length || survivorProfileValues[index] == null)
                return;
            survivorProfileValues[index].text = label + "   <b><color=#E3DFC7>" + value + "</color></b>";
        }

        // ---------- assignments list ----------
        public void RefreshAssignments(List<Party> parties, int nightsInLevel)
        {
            var sb = new StringBuilder();
            foreach (var p in parties)
            {
                var names = p.Members.Select(m => m.Name + " " + Risk(Formulas.KidnapChance(m, p, nightsInLevel, cfg)));
                sb.AppendLine(p.Task + ": " + (p.Members.Count == 0 ? "-" : string.Join(", ", names)));
            }
            var idle = team.Where(s => s.Status == Status.Ready && !parties.Any(p => p.Members.Contains(s))).Select(s => s.Name);
            sb.AppendLine("Stays at camp: " + (idle.Any() ? string.Join(", ", idle) : "nobody"));
            Set(assignmentsText, sb.ToString());

            PlaceSurvivorCards(parties);
            FillTaskSlots(firewoodSlotTexts, parties.FirstOrDefault(p => p.Task == Resource.Firewood), nightsInLevel);
            FillTaskSlots(waterSlotTexts, parties.FirstOrDefault(p => p.Task == Resource.Water), nightsInLevel);
            FillTaskSlots(foodSlotTexts, parties.FirstOrDefault(p => p.Task == Resource.Food), nightsInLevel);
            RefreshSurvivorCards();
        }

        void PlaceSurvivorCards(List<Party> parties)
        {
            if (team == null || survivorCardButtons == null || survivorCardTray == null)
                return;

            for (int i = 0; i < team.Count && i < survivorCardButtons.Length; i++)
            {
                Button button = survivorCardButtons[i];
                if (button == null)
                    continue;

                Survivor survivor = team[i];
                Party assignedParty = parties.FirstOrDefault(p => p.Members.Contains(survivor));
                RectTransform targetSlot = null;
                if (assignedParty != null)
                {
                    int slotIndex = assignedParty.Members.IndexOf(survivor);
                    RectTransform[] slots = SlotsFor(assignedParty.Task);
                    if (slotIndex >= 0 && slots != null && slotIndex < slots.Length)
                        targetSlot = slots[slotIndex];
                }

                RectTransform card = button.transform as RectTransform;
                if (card == null)
                    continue;

                if (targetSlot != null)
                {
                    card.SetParent(targetSlot, false);
                    card.anchorMin = Vector2.zero;
                    card.anchorMax = Vector2.one;
                    card.offsetMin = new Vector2(4f, 4f);
                    card.offsetMax = new Vector2(-4f, -4f);
                }
                else
                {
                    card.SetParent(survivorCardTray, false);
                    card.SetSiblingIndex(Mathf.Min(i, survivorCardTray.childCount - 1));
                    card.anchorMin = Vector2.zero;
                    card.anchorMax = Vector2.one;
                    card.offsetMin = Vector2.zero;
                    card.offsetMax = Vector2.zero;
                }
            }
        }

        RectTransform[] SlotsFor(Resource resource)
        {
            switch (resource)
            {
                case Resource.Firewood: return firewoodSlotContainers;
                case Resource.Water: return waterSlotContainers;
                case Resource.Food: return foodSlotContainers;
                default: return null;
            }
        }

        void FillTaskSlots(TMP_Text[] slots, Party party, int nightsInLevel)
        {
            if (slots == null)
                return;

            for (int i = 0; i < slots.Length; i++)
            {
                TMP_Text slot = slots[i];
                if (slot == null)
                    continue;

                // The survivor's full card occupies assigned slots; only empty slots show a plus.
                Set(slot, party != null && i < party.Members.Count ? "" : "+");
            }
        }

        void RefreshSurvivorCards()
        {
            RefreshSurvivorTrayLayout();
            if (team == null)
                return;

            for (int i = 0; i < team.Count; i++)
            {
                Survivor survivor = team[i];
                bool ready = survivor.Status == Status.Ready;
                if (survivorCardNameTexts != null && i < survivorCardNameTexts.Length)
                {
                    TMP_Text nameText = survivorCardNameTexts[i];
                    Set(nameText, survivor.Name);
                    if (nameText != null)
                    {
                        RectTransform nameRect = nameText.rectTransform;
                        nameRect.anchorMin = new Vector2(0.025f, 0.01f);
                        nameRect.anchorMax = new Vector2(0.975f, 0.17f);
                        nameRect.offsetMin = Vector2.zero;
                        nameRect.offsetMax = Vector2.zero;
                    }
                }

                if (survivorCardButtons != null && i < survivorCardButtons.Length && survivorCardButtons[i] != null)
                {
                    Button cardButton = survivorCardButtons[i];
                    cardButton.interactable = ready;

                    TMP_Text oldStatusText = cardButton.GetComponentsInChildren<TMP_Text>(true)
                        .FirstOrDefault(text => text.name.StartsWith("SurvivorStatus_", System.StringComparison.Ordinal));
                    if (oldStatusText != null)
                    {
                        oldStatusText.text = "";
                        oldStatusText.gameObject.SetActive(false);
                    }

                    string cardName = cardButton.name.StartsWith("Card_", System.StringComparison.Ordinal)
                        ? cardButton.name.Substring("Card_".Length)
                        : "";
                    Transform portrait = !string.IsNullOrEmpty(cardName)
                        ? cardButton.transform.Find("Portrait_" + cardName)
                        : null;
                    if (portrait != null)
                    {
                        Image portraitImage = portrait.GetComponent<Image>();
                        if (portraitImage != null)
                            portraitImage.preserveAspect = true;

                        Transform plusPlaceholder = portrait.Find("PortraitPlus_" + cardName);
                        if (plusPlaceholder != null)
                            plusPlaceholder.gameObject.SetActive(false);

                        RectTransform portraitRect = portrait as RectTransform;
                        if (portraitRect != null)
                        {
                            portraitRect.anchorMin = new Vector2(0.12f, 0.18f);
                            portraitRect.anchorMax = new Vector2(0.88f, 0.96f);
                            portraitRect.offsetMin = Vector2.zero;
                            portraitRect.offsetMax = Vector2.zero;
                        }
                    }
                }
            }
        }

        void RefreshSurvivorTrayLayout()
        {
            if (survivorCardTray == null)
                return;

            GridLayoutGroup grid = survivorCardTray.GetComponent<GridLayoutGroup>();
            if (grid != null)
                grid.constraintCount = Mathf.Max(1, survivorCardTray.childCount);
        }

        // ---------- plan preview (runs 1,000 simulated evenings, call when assignments change) ----------
        public void RefreshPlan(List<Party> parties, int peopleAlive, int nightsInLevel)
        {
            var pv = Evening.Evaluate(parties, inv, peopleAlive, nightsInLevel, cfg);
            Set(planSafeText, "Everyone safe: " + Good(pv.ChanceAllSafe));
            Set(planTakenText, "Expected people taken: " + pv.AvgTaken.ToString("0.0"));
            Set(planFirewoodText, "Enough firewood: " + Good(pv.ChanceMeetNeed[Resource.Firewood]));
            Set(planWaterText, "Enough water: " + Good(pv.ChanceMeetNeed[Resource.Water]));
            Set(planFoodText, "Enough food: " + Good(pv.ChanceMeetNeed[Resource.Food]));
        }

        // Convenience: refresh everything the evening screen shows
        public void RefreshEvening(List<Party> parties, int peopleAlive, int nightsInLevel)
        {
            RefreshInventory(peopleAlive);
            RefreshAssignments(parties, nightsInLevel);
            RefreshPlan(parties, peopleAlive, nightsInLevel);
        }

        // ---------- morning after the fade-out ----------
        public void ShowMorningReport(GatherReport evening, NightResult night)
        {
            Canvas rootCanvas = GetComponent<Canvas>();
            if (rootCanvas != null)
            {
                rootCanvas.overrideSorting = true;
                rootCanvas.sortingOrder = NightCanvasSortingOrder;
            }

            morningReportLines.Clear();
            foreach (var survivor in evening.Taken)
                morningReportLines.Add(survivor.Name + " never came back from the trip.");
            if (night.Attacked && night.Victim != null)
                morningReportLines.Add(night.Victim.Name + " was abducted in the night.");
            if (!evening.Taken.Any() && !night.Attacked)
                morningReportLines.Add("The night passed quietly.");
            if (night.Shortages > 0)
                morningReportLines.Add("You ran short of " + night.Shortages + " supply type(s). Everyone feels worse today.");

            if (reportScreen != null)
            {
                Canvas fadeCanvas = reportScreen.GetComponent<Canvas>();
                if (fadeCanvas == null)
                    fadeCanvas = reportScreen.AddComponent<Canvas>();
                fadeCanvas.overrideSorting = true;
                fadeCanvas.sortingOrder = FadeCanvasSortingOrder;

                Image backdrop = reportScreen.GetComponent<Image>();
                if (backdrop != null)
                    backdrop.color = UnityEngine.Color.black;
                for (int i = 0; i < reportScreen.transform.childCount; i++)
                    reportScreen.transform.GetChild(i).gameObject.SetActive(false);

                reportScreen.SetActive(true);
                if (reportFadeRoutine != null)
                    StopCoroutine(reportFadeRoutine);
                if (reportFadeGroup != null)
                {
                    reportFadeGroup.alpha = 0f;
                    reportFadeRoutine = StartCoroutine(FadeToBlackThenShowDialogue());
                }
            }
        }

        IEnumerator FadeToBlackThenShowDialogue()
        {
            float fadeDuration = Mathf.Max(reportFadeDuration, 2.5f);
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                reportFadeGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / fadeDuration));
                yield return null;
            }

            reportFadeGroup.alpha = 1f;
            reportFadeRoutine = null;
            if (assignmentScreen != null)
                assignmentScreen.SetActive(false);

            DialogueManager dialogueManager = DialogueManager.Instance;
            if (dialogueManager == null || dialogueManager.IsActive)
            {
                Debug.LogError("Cannot show the night report because the DialogueManager is missing or already active.", this);
                yield break;
            }

            DialogueData reportDialogue = ScriptableObject.CreateInstance<DialogueData>();
            reportDialogue.name = "Night Report";
            reportDialogue.lines = morningReportLines.Select(line => new DialogueLine
            {
                speaker = string.Empty,
                portrait = null,
                text = line
            }).ToArray();

            previousDialogueCanvasOrder = dialogueManager.CanvasSortingOrder;
            changedDialogueCanvasOrder = true;
            dialogueManager.SetCanvasSortingOrder(ReportDialogueSortingOrder);
            dialogueManager.StartDialogue(reportDialogue, () =>
            {
                if (changedDialogueCanvasOrder)
                {
                    dialogueManager.SetCanvasSortingOrder(previousDialogueCanvasOrder);
                    changedDialogueCanvasOrder = false;
                }
                Destroy(reportDialogue);
                TaskAssigner assigner = GetComponent<TaskAssigner>();
                dialogueManager.FadeBlackOverlayOut(
                    Mathf.Max(reportFadeDuration, 2.5f),
                    () =>
                    {
                        if (assigner != null)
                            assigner.NextEvening();
                    },
                    () => reportFadeRoutine = null);
            });
        }

        public void ShowAssignmentScreen()
        {
            Canvas rootCanvas = GetComponent<Canvas>();
            if (rootCanvas != null)
            {
                rootCanvas.overrideSorting = true;
                rootCanvas.sortingOrder = NightCanvasSortingOrder;
            }
            if (reportFadeRoutine != null)
            {
                StopCoroutine(reportFadeRoutine);
                reportFadeRoutine = null;
            }
            if (reportScreen != null)
                reportScreen.SetActive(false);
            if (assignmentScreen != null)
                assignmentScreen.SetActive(true);
        }

        public void ClearMorningReport()
        {
            morningReportLines.Clear();
            Set(morningReportText, "");
            ShowAssignmentScreen();
        }

        public void AddMorningReportLine(string line)
        {
            if (!string.IsNullOrWhiteSpace(line))
                morningReportLines.Add(line);
        }

        public void ClearSelectedSurvivor()
        {
            Set(selNameText, ""); Set(selStatusText, ""); Set(selRiskText, "");
            if (survivorRadar != null)
                survivorRadar.SetValues(0f, 0f, 0f, 0f, 0f);
            if (survivorProfileValues != null)
                foreach (TMP_Text value in survivorProfileValues) Set(value, "");
            Set(capacityBadgeText, "");
        }

        // ---------- helpers ----------
        static void Set(TMP_Text t, string s) { if (t != null) t.text = s; }
        static string Color(string s, string hex) { return "<color=" + hex + ">" + s + "</color>"; }

        // Risk shown as Low/Medium/High/Critical, optionally with the number
        string Risk(double p)
        {
            string band, hex;
            if (p < 0.08) { band = "Low"; hex = "#8fd16c"; }
            else if (p < 0.20) { band = "Medium"; hex = "#f2c94a"; }
            else if (p < 0.35) { band = "High"; hex = "#ff8a5c"; }
            else { band = "Critical"; hex = "#ff4d4d"; }
            return Color(showPercent ? band + " " + (p * 100).ToString("0") + "%" : band, hex);
        }

        // For "chance things go well": green when high
        static string Good(double p)
        {
            string hex = p >= 0.75 ? "#8fd16c" : p >= 0.4 ? "#f2c94a" : "#ff8a5c";
            return Color((p * 100).ToString("0") + "%", hex);
        }
    }
}
