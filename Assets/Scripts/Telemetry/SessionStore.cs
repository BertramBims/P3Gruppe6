using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Keeps the sessions as files on the player's PC. New and changed ones are in "Pending",
/// and they move to "Sent" when the Google Sheet has them.
/// The files are the backup too: a tester can send the whole folder by hand.
/// </summary>
public static class SessionStore
{
    private const string Extension = ".json";

    public static string Folder => Path.Combine(Application.persistentDataPath, "Telemetry");

    private static string PendingFolder => Path.Combine(Folder, "Pending");
    private static string SentFolder => Path.Combine(Folder, "Sent");

    public static void Save(SessionRecord record)
    {
        try
        {
            Directory.CreateDirectory(PendingFolder);
            string path = GetPendingPath(record.sessionId);

            // Write to a separate file first: a crash halfway through can then never ruin the real one.
            string tempPath = path + ".tmp";
            File.WriteAllText(tempPath, JsonUtility.ToJson(record, prettyPrint: true));

            if (File.Exists(path)) File.Delete(path);
            File.Move(tempPath, path);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            // A full disk must never stop the game.
            Debug.LogWarning($"Could not save the session data: {e.Message}");
        }
    }

    /// <summary>The ids of the sessions that still have to be sent.</summary>
    public static string[] GetPendingIds()
    {
        if (!Directory.Exists(PendingFolder)) return Array.Empty<string>();

        string[] ids = Directory.GetFiles(PendingFolder, "*" + Extension);

        for (int i = 0; i < ids.Length; i++)
        {
            ids[i] = Path.GetFileNameWithoutExtension(ids[i]);
        }

        return ids;
    }

    /// <summary>Returns null if the file can't be read.</summary>
    public static string ReadPending(string id)
    {
        try
        {
            return File.ReadAllText(GetPendingPath(id));
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogWarning($"Could not read the session data: {e.Message}");
            return null;
        }
    }

    /// <summary>Call this with the text that was sent. If the session was saved again meanwhile, it stays pending.</summary>
    public static void MarkSent(string id, string sentJson)
    {
        if (ReadPending(id) != sentJson) return;

        try
        {
            Directory.CreateDirectory(SentFolder);
            string sentPath = Path.Combine(SentFolder, id + Extension);

            if (File.Exists(sentPath)) File.Delete(sentPath);
            File.Move(GetPendingPath(id), sentPath);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            // It's sent again later. The sheet replaces the old rows, so nothing is counted twice.
            Debug.LogWarning($"Could not move the session data: {e.Message}");
        }
    }

    private static string GetPendingPath(string id)
    {
        return Path.Combine(PendingFolder, id + Extension);
    }
}
