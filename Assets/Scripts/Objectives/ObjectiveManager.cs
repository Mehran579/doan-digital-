using System;
using System.Collections.Generic;
using UnityEngine;

public class ObjectiveManager : MonoBehaviour
{
    private static ObjectiveManager _instance;

    public static ObjectiveManager Instance
    {
        get
        {
            if (_instance == null)
                _instance = FindAnyObjectByType<ObjectiveManager>();
            return _instance;
        }
        private set => _instance = value;
    }

    [Serializable]
    public class ObjectiveProgress
    {
        public ObjectiveData objectiveData;
        public int[] stepProgress;

        public bool IsCompleted
        {
            get
            {
                if (objectiveData == null || objectiveData.steps == null || objectiveData.steps.Length == 0 ||
                    stepProgress == null || stepProgress.Length != objectiveData.steps.Length)
                    return false;

                for (int i = 0; i < objectiveData.steps.Length; i++)
                {
                    ObjectiveStep step = objectiveData.steps[i];
                    if (step == null)
                        continue;

                    int requiredAmount = Mathf.Max(1, step.requiredAmount);
                    if (stepProgress[i] < requiredAmount)
                        return false;
                }

                return true;
            }
        }
    }

    [Header("Initial / Active Objectives")]
    [Tooltip("Starting objectives can be assigned in Inspector or started dynamically at runtime")]
    [SerializeField] private List<ObjectiveData> startingObjectives = new();
    [SerializeField] private List<ObjectiveProgress> activeObjectives = new();

    private readonly List<PendingObjectiveProgress> pendingObjectives = new();
    private readonly Queue<DialogueData> pendingDialogues = new();

    private class PendingObjectiveProgress
    {
        public ObjectiveData objectiveData;
        public readonly Dictionary<string, int> stepProgress = new();
    }

    public event Action<ObjectiveData> OnObjectiveUpdated;
    public event Action<ObjectiveData> OnObjectiveCompleted;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
    }

    private void Start()
    {
        // DialogueManager has completed Awake by the time scene-start objectives run.
        if (startingObjectives == null)
            return;

        foreach (ObjectiveData objective in startingObjectives)
        {
            if (objective != null)
                StartObjective(objective);
        }
    }

    private void Update()
    {
        DialogueManager dialogueManager = DialogueManager.Instance;
        if (dialogueManager == null)
            return;

        while (pendingDialogues.Count > 0)
            dialogueManager.QueueDialogue(pendingDialogues.Dequeue());
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
        pendingDialogues.Clear();
    }

    public void StartObjective(ObjectiveData objective)
    {
        if (objective == null || string.IsNullOrWhiteSpace(objective.objectiveID) ||
            objective.steps == null || objective.steps.Length == 0)
        {
            Debug.LogWarning("[ObjectiveManager] Cannot start an objective with a missing ID or steps.", this);
            return;
        }

        string objectiveID = objective.objectiveID.Trim();
        if (activeObjectives.Exists(x =>
            x != null && x.objectiveData != null && x.objectiveData.objectiveID == objectiveID))
            return;

        ObjectiveProgress progress = new ObjectiveProgress
        {
            objectiveData = objective,
            stepProgress = new int[objective.steps.Length]
        };

        ApplyPendingProgress(objective, progress);
        activeObjectives.Add(progress);

        OnObjectiveUpdated?.Invoke(objective);
        QueueObjectiveDialogue(objective.startDialogue);

        if (progress.IsCompleted)
        {
            OnObjectiveCompleted?.Invoke(objective);
            QueueObjectiveDialogue(objective.completionDialogue);
        }
    }

    /// <summary>
    /// Adds progress even before an objective is revealed. Hidden progress is
    /// applied when StartObjective is called.
    /// </summary>
    public void AddProgress(ObjectiveData objective, string stepID, int amount = 1)
    {
        if (objective == null || string.IsNullOrWhiteSpace(objective.objectiveID) ||
            objective.steps == null || string.IsNullOrWhiteSpace(stepID) || amount <= 0)
            return;

        ObjectiveProgress activeProgress = activeObjectives.Find(x =>
            x != null && x.objectiveData != null && x.objectiveData.objectiveID == objective.objectiveID);

        if (activeProgress != null)
        {
            AddProgress(activeProgress, stepID, amount);
            return;
        }

        ObjectiveStep step = Array.Find(objective.steps, x => x != null && x.stepID == stepID);
        if (step == null)
        {
            Debug.LogWarning($"Step ID '{stepID}' not found in objective '{objective.objectiveID}'.", this);
            return;
        }

        PendingObjectiveProgress pending = pendingObjectives.Find(x =>
            x.objectiveData != null && x.objectiveData.objectiveID == objective.objectiveID);

        if (pending == null)
        {
            pending = new PendingObjectiveProgress { objectiveData = objective };
            pendingObjectives.Add(pending);
        }

        pending.stepProgress.TryGetValue(stepID, out int currentAmount);
        int requiredAmount = Mathf.Max(1, step.requiredAmount);
        pending.stepProgress[stepID] = Mathf.Min(currentAmount + amount, requiredAmount);
    }

    public void AddProgress(string objectiveID, string stepID, int amount = 1)
    {
        if (string.IsNullOrWhiteSpace(objectiveID))
            return;

        ObjectiveProgress progress = activeObjectives.Find(x =>
            x != null && x.objectiveData != null && x.objectiveData.objectiveID == objectiveID);

        if (progress != null)
            AddProgress(progress, stepID, amount);
    }

    private void AddProgress(ObjectiveProgress progress, string stepID, int amount)
    {
        if (progress == null || progress.objectiveData == null || progress.IsCompleted ||
            string.IsNullOrWhiteSpace(stepID) || amount <= 0)
            return;

        if (progress.objectiveData.steps == null)
            return;

        if (progress.stepProgress == null || progress.stepProgress.Length != progress.objectiveData.steps.Length)
            progress.stepProgress = new int[progress.objectiveData.steps.Length];

        for (int i = 0; i < progress.objectiveData.steps.Length; i++)
        {
            ObjectiveStep step = progress.objectiveData.steps[i];
            if (step == null || step.stepID != stepID)
                continue;

            int requiredAmount = Mathf.Max(1, step.requiredAmount);
            int previousAmount = progress.stepProgress[i];
            progress.stepProgress[i] = Mathf.Min(previousAmount + amount, requiredAmount);

            OnObjectiveUpdated?.Invoke(progress.objectiveData);

            if (previousAmount < requiredAmount && progress.stepProgress[i] >= requiredAmount)
                QueueObjectiveDialogue(step.completionDialogue);

            if (progress.IsCompleted)
            {
                OnObjectiveCompleted?.Invoke(progress.objectiveData);
                QueueObjectiveDialogue(progress.objectiveData.completionDialogue);
            }

            return;
        }

        Debug.LogWarning($"Step ID '{stepID}' not found in objective '{progress.objectiveData.objectiveID}'.", this);
    }

    private void ApplyPendingProgress(ObjectiveData objective, ObjectiveProgress progress)
    {
        int pendingIndex = pendingObjectives.FindIndex(x =>
            x.objectiveData != null && x.objectiveData.objectiveID == objective.objectiveID);

        if (pendingIndex < 0)
            return;

        PendingObjectiveProgress pending = pendingObjectives[pendingIndex];
        for (int i = 0; i < objective.steps.Length; i++)
        {
            ObjectiveStep step = objective.steps[i];
            if (step == null || string.IsNullOrWhiteSpace(step.stepID))
                continue;

            if (pending.stepProgress.TryGetValue(step.stepID, out int amount))
                progress.stepProgress[i] = Mathf.Min(amount, Mathf.Max(1, step.requiredAmount));
        }

        pendingObjectives.RemoveAt(pendingIndex);
    }

    private void QueueObjectiveDialogue(DialogueData dialogue)
    {
        if (dialogue == null)
            return;

        DialogueManager dialogueManager = DialogueManager.Instance;
        if (dialogueManager != null)
            dialogueManager.QueueDialogue(dialogue);
        else
            pendingDialogues.Enqueue(dialogue);
    }

    public void RemoveObjective(string objectiveID)
    {
        if (string.IsNullOrWhiteSpace(objectiveID))
            return;

        activeObjectives.RemoveAll(x =>
            x != null && x.objectiveData != null && x.objectiveData.objectiveID == objectiveID);
        OnObjectiveUpdated?.Invoke(null);
    }

    public IReadOnlyList<ObjectiveProgress> GetActiveObjectives() => activeObjectives;

    public ObjectiveProgress GetObjectiveProgress(string objectiveID)
    {
        if (string.IsNullOrWhiteSpace(objectiveID))
            return null;

        return activeObjectives.Find(x =>
            x != null && x.objectiveData != null && x.objectiveData.objectiveID == objectiveID);
    }
}
