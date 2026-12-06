using UnityEditor;
using UnityEngine;

public static class OpenSaveFolder
{
    [MenuItem("Tools/Open Saves Folder")]
    public static void Open()
    {
        EditorUtility.RevealInFinder(Application.persistentDataPath);
    }
}

