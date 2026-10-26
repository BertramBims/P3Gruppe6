using System;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveData
{
    public DuckSoldierInstance[] soldiers;
}

public static class SaveSystem
{
    private static string SavePath =>
        Path.Combine(Application.persistentDataPath, "duckarmy_save.json");

    public static void Save(DuckArmyManager manager)
    {
        var data = new SaveData { soldiers = manager.ownedSoldiers };
        string json = JsonUtility.ToJson(data, prettyPrint: true);
        File.WriteAllText(SavePath, json);
    }

    public static SaveData Load()
    {
        if (!File.Exists(SavePath)) return null;
        string json = File.ReadAllText(SavePath);
        return JsonUtility.FromJson<SaveData>(json);
    }
}
