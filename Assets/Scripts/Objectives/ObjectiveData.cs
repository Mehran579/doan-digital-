using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Objectives/Objective")]
public class ObjectiveData : ScriptableObject
{
    [Tooltip("Stable ID used by triggers and save/progress logic.")]
    public string objectiveID;
    public string title;
    [TextArea] public string description;

    [Header("Dialogue")]
    [Tooltip("Optional dialogue queued when this objective becomes active.")]
    public DialogueData startDialogue;
    [Tooltip("Optional dialogue queued when all objective steps are complete.")]
    public DialogueData completionDialogue;

    public ObjectiveStep[] steps;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (steps == null)
            return;

        HashSet<string> seenStepIDs = new HashSet<string>();
        for (int i = 0; i < steps.Length; i++)
        {
            ObjectiveStep step = steps[i];
            if (step == null)
                continue;

            if (string.IsNullOrWhiteSpace(step.stepID))
                step.stepID = "step_" + (i + 1);
            else
                step.stepID = step.stepID.Trim();

            step.requiredAmount = Mathf.Max(1, step.requiredAmount);
            if (!seenStepIDs.Add(step.stepID))
                Debug.LogWarning($"Objective '{name}' has a duplicate step ID '{step.stepID}'.", this);
        }
    }
#endif
}

[System.Serializable]
public class ObjectiveStep
{
    public string stepID;
    public string description;
    [Min(1)] public int requiredAmount = 1;
    [Tooltip("Optional dialogue queued when this step is completed.")]
    public DialogueData completionDialogue;
}
