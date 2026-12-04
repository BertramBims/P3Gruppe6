using System;
using System.Text;
using UnityEngine;

/// <summary>
/// Who is playing, and whether they agreed to share their data. Kept in PlayerPrefs on this PC.
/// Nothing is recorded or sent before the player has agreed.
/// </summary>
public static class TelemetryPlayer
{
    private const string ChoiceKey = "Telemetry.Choice";
    private const string CodeKey = "Telemetry.PlayerCode";
    private const string InstallKey = "Telemetry.InstallId";

    private const int MinCodeLength = 2;
    private const int MaxCodeLength = 10;

    private enum Choice
    {
        NotAsked,
        Agreed,
        Declined
    }

    public static bool HasBeenAsked => CurrentChoice != Choice.NotAsked;
    public static bool HasAgreed => CurrentChoice == Choice.Agreed;

    /// <summary>The code the tester was given, e.g. "P01".</summary>
    public static string Code => PlayerPrefs.GetString(CodeKey, "");

    /// <summary>A random id for this PC. Shows if two testers typed the same code, or one tester changed theirs.</summary>
    public static string InstallId
    {
        get
        {
            string id = PlayerPrefs.GetString(InstallKey, "");

            if (id.Length == 0)
            {
                id = Guid.NewGuid().ToString("N").Substring(0, 8);
                PlayerPrefs.SetString(InstallKey, id);
                PlayerPrefs.Save();
            }

            return id;
        }
    }

    private static Choice CurrentChoice => (Choice)PlayerPrefs.GetInt(ChoiceKey, (int)Choice.NotAsked);

    /// <summary>Returns false, and changes nothing, if the code can't be used.</summary>
    public static bool TryAgree(string typedCode)
    {
        string code = CleanCode(typedCode);

        if (code.Length < MinCodeLength || code.Length > MaxCodeLength) return false;

        PlayerPrefs.SetString(CodeKey, code);
        SaveChoice(Choice.Agreed);
        return true;
    }

    public static void Decline()
    {
        SaveChoice(Choice.Declined);
    }

    // " p-01 " and "P01" must be the same player in the sheet.
    private static string CleanCode(string typedCode)
    {
        StringBuilder code = new StringBuilder();

        foreach (char character in typedCode)
        {
            if (char.IsLetterOrDigit(character)) code.Append(char.ToUpperInvariant(character));
        }

        return code.ToString();
    }

    private static void SaveChoice(Choice choice)
    {
        PlayerPrefs.SetInt(ChoiceKey, (int)choice);
        PlayerPrefs.Save();
    }
}
