using System.IO;
using UnityEditor;

[InitializeOnLoad]
static class NightTaskReferenceUIAutoBuild
{
    const string BuildMarker = "Assets/Editor/NightTaskReferenceUIBuilder.run";

    static NightTaskReferenceUIAutoBuild()
    {
        EditorApplication.delayCall += BuildIfRequested;
    }

    static void BuildIfRequested()
    {
        if (!File.Exists(BuildMarker))
            return;

        File.Delete(BuildMarker);
        NightTaskReferenceUIBuilder.BuildReferenceUI();
    }
}
