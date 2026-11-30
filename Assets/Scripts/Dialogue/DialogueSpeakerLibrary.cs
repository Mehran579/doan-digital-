using System;
using UnityEngine;

[Serializable]
public class DialogueSpeakerProfile
{
    public string speakerName;
    public Sprite portrait;
}

[CreateAssetMenu(fileName = "DialogueSpeakerLibrary", menuName = "Dialogue/Speaker Library")]
public class DialogueSpeakerLibrary : ScriptableObject
{
    public DialogueSpeakerProfile[] speakers;
}
