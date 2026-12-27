using UnityEngine;

public static class SelectedCharacterData
{
    public static int selectedIndex = 0;
    public static string selectedName = "";
    public static RuntimeAnimatorController selectedAnimatorController = null;
    public static GameObject selectedCharacterPrefab = null;

    public static void Clear()
    {
        selectedIndex = 0;
        selectedName = "";
        selectedAnimatorController = null;
        selectedCharacterPrefab = null;
    }
}