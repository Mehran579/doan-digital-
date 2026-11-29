using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DialogueData))]
public class DialogueDataEditor : Editor
{
    const string SpeakerLibraryPath = "Assets/Data/Dialogue Speakers/DialogueSpeakerLibrary.asset";

    SerializedProperty lines;
    DialogueSpeakerLibrary speakerLibrary;

    void OnEnable()
    {
        lines = serializedObject.FindProperty("lines");
        speakerLibrary = AssetDatabase.LoadAssetAtPath<DialogueSpeakerLibrary>(SpeakerLibraryPath);
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.HelpBox(
            "Choose an existing speaker to fill in their name and portrait automatically, or enter a new speaker for this line.",
            MessageType.Info);

        if (speakerLibrary == null)
        {
            EditorGUILayout.HelpBox($"Speaker library not found at {SpeakerLibraryPath}.", MessageType.Error);
            if (GUILayout.Button("Refresh Speaker Library"))
                speakerLibrary = AssetDatabase.LoadAssetAtPath<DialogueSpeakerLibrary>(SpeakerLibraryPath);
        }

        if (lines == null)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("lines"), true);
            serializedObject.ApplyModifiedProperties();
            return;
        }

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Dialogue Lines", EditorStyles.boldLabel);
        if (GUILayout.Button("+", GUILayout.Width(28)))
            lines.InsertArrayElementAtIndex(lines.arraySize);
        EditorGUILayout.EndHorizontal();

        for (int i = 0; i < lines.arraySize; i++)
            DrawLine(lines.GetArrayElementAtIndex(i), i);

        serializedObject.ApplyModifiedProperties();
    }

    void DrawLine(SerializedProperty line, int index)
    {
        SerializedProperty mode = line.FindPropertyRelative("speakerMode");
        SerializedProperty key = line.FindPropertyRelative("existingSpeakerKey");
        SerializedProperty newName = line.FindPropertyRelative("newSpeakerName");
        SerializedProperty newPortrait = line.FindPropertyRelative("newSpeakerPortrait");
        SerializedProperty speaker = line.FindPropertyRelative("speaker");
        SerializedProperty portrait = line.FindPropertyRelative("portrait");
        SerializedProperty text = line.FindPropertyRelative("text");

        MigrateLegacySpeaker(mode, key, newName, newPortrait, speaker, portrait);

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Line {index + 1}", EditorStyles.boldLabel);
        if (GUILayout.Button("Remove", GUILayout.Width(64)))
        {
            lines.DeleteArrayElementAtIndex(index);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            return;
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.PropertyField(mode, new GUIContent("Speaker option"));
        if ((DialogueSpeakerMode)mode.enumValueIndex == DialogueSpeakerMode.ExistingSpeaker)
            DrawExistingSpeaker(key, speaker, portrait);
        else
            DrawNewSpeaker(newName, newPortrait, speaker, portrait);

        EditorGUILayout.PropertyField(text, new GUIContent("Dialogue"));
        EditorGUILayout.EndVertical();
    }

    void DrawExistingSpeaker(SerializedProperty key, SerializedProperty speaker, SerializedProperty portrait)
    {
        List<DialogueSpeakerProfile> profiles = GetSpeakerProfiles();
        if (profiles.Count == 0)
        {
            EditorGUILayout.HelpBox("Add speaker names to the Dialogue Speaker Library first.", MessageType.Warning);
            return;
        }

        List<string> names = profiles.ConvertAll(profile => profile.speakerName);
        int selected = names.IndexOf(key.stringValue);
        if (selected < 0)
            selected = 0;
        selected = EditorGUILayout.Popup("Existing speaker", selected, names.ToArray());

        DialogueSpeakerProfile profile = profiles[selected];
        key.stringValue = profile.speakerName;
        speaker.stringValue = profile.speakerName;
        portrait.objectReferenceValue = profile.portrait;
        if (profile.portrait == null)
            EditorGUILayout.HelpBox("This speaker has no portrait yet. Assign one in the Dialogue Speaker Library.", MessageType.None);
    }

    static void DrawNewSpeaker(
        SerializedProperty newName,
        SerializedProperty newPortrait,
        SerializedProperty speaker,
        SerializedProperty portrait)
    {
        if (string.IsNullOrEmpty(newName.stringValue) && !string.IsNullOrEmpty(speaker.stringValue))
        {
            newName.stringValue = speaker.stringValue;
            newPortrait.objectReferenceValue = portrait.objectReferenceValue;
        }

        EditorGUILayout.PropertyField(newName, new GUIContent("New speaker name"));
        EditorGUILayout.PropertyField(newPortrait, new GUIContent("New speaker portrait"));
        speaker.stringValue = newName.stringValue;
        portrait.objectReferenceValue = newPortrait.objectReferenceValue;
    }

    void MigrateLegacySpeaker(
        SerializedProperty mode,
        SerializedProperty key,
        SerializedProperty newName,
        SerializedProperty newPortrait,
        SerializedProperty speaker,
        SerializedProperty portrait)
    {
        if ((DialogueSpeakerMode)mode.enumValueIndex == DialogueSpeakerMode.NewSpeaker &&
            !string.IsNullOrEmpty(newName.stringValue))
            return;

        if (!string.IsNullOrEmpty(key.stringValue) || string.IsNullOrEmpty(speaker.stringValue))
            return;

        if (speakerLibrary != null)
        {
            foreach (DialogueSpeakerProfile profile in speakerLibrary.speakers)
            {
                if (profile == null || profile.speakerName != speaker.stringValue)
                    continue;

                mode.enumValueIndex = (int)DialogueSpeakerMode.ExistingSpeaker;
                key.stringValue = profile.speakerName;
                portrait.objectReferenceValue = profile.portrait;
                return;
            }
        }

        mode.enumValueIndex = (int)DialogueSpeakerMode.NewSpeaker;
        newName.stringValue = speaker.stringValue;
        newPortrait.objectReferenceValue = portrait.objectReferenceValue;
    }

    List<DialogueSpeakerProfile> GetSpeakerProfiles()
    {
        List<DialogueSpeakerProfile> profiles = new();
        if (speakerLibrary == null || speakerLibrary.speakers == null)
            return profiles;

        foreach (DialogueSpeakerProfile profile in speakerLibrary.speakers)
            if (profile != null && !string.IsNullOrWhiteSpace(profile.speakerName))
                profiles.Add(profile);
        return profiles;
    }
}
