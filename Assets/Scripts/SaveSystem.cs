using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// New fields get their default value when an older save file is loaded, so old saves keep working.
[Serializable]
public class SaveData
{
    public DuckSoldierInstance[] soldiers = new DuckSoldierInstance[0];

    public List<string> unlockedIds = new List<string>();
    public List<UnlockProgress> unlockProgress = new List<UnlockProgress>();
    public string goalId = "";
    public string equippedHatId = "";
    public List<string> armyIds = new List<string>();
    public float totalFocusedSeconds;
    public List<string> beatenLevelIds = new List<string>();
    public string selectedLevelId = "";
}

[Serializable]
public class UnlockProgress
{
    public string id;
    public float focusedSeconds;
}

public static class SaveSystem
{
    private static string SavePath =>
        Path.Combine(Application.persistentDataPath, "duckarmy_save.json");

    private static string BackupPath => SavePath + ".bak";

    public static void Save(SaveData data)
    {
        string json = JsonUtility.ToJson(data, prettyPrint: true);

        // Write to a separate file first: a crash halfway through can then never ruin the real save.
        string tempPath = SavePath + ".tmp";
        File.WriteAllText(tempPath, json);

        if (File.Exists(SavePath))
            File.Replace(tempPath, SavePath, BackupPath);
        else
            File.Move(tempPath, SavePath);
    }

    /// <summary>Returns a fresh save if there is none yet.</summary>
    public static SaveData Load()
    {
        return TryLoad(SavePath) ?? TryLoad(BackupPath) ?? new SaveData();
    }

    private static SaveData TryLoad(string path)
    {
        if (!File.Exists(path)) return null;

        try
        {
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
        }
        catch (Exception e)
        {
            Debug.LogError($"Could not read the save file {path}: {e.Message}");
            return null;
        }
    }
}
