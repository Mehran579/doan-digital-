using UnityEngine;

[System.Serializable]
public enum DialogueSpeakerMode
{
    ExistingSpeaker,
    NewSpeaker
}

[System.Serializable]
public class DialogueLine
{
    [HideInInspector] public DialogueSpeakerMode speakerMode;
    [HideInInspector] public string existingSpeakerKey;
    [HideInInspector] public string newSpeakerName;
    [HideInInspector] public Sprite newSpeakerPortrait;

    // Kept as resolved values so existing dialogue assets and runtime UI stay compatible.
    public string speaker;
    public Sprite portrait; // optional
    [TextArea(2, 5)] public string text;
}

[CreateAssetMenu(fileName = "NewDialogue", menuName = "Dialogue/Dialogue Data")]
public class DialogueData : ScriptableObject
{
    public DialogueLine[] lines;
}
