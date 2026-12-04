using System;
using System.Collections.Generic;

/// <summary>
/// Everything that is saved and sent about one session. It becomes JSON, so the field names
/// must match the ones in Telemetry/GoogleSheet.gs.
/// Keep personal data out: no names, no app names, no window titles, nothing from the webcam itself.
/// </summary>
[Serializable]
public class SessionRecord
{
    public string sessionId = "";
    public int revision; // goes up with every save, so the sheet can ignore an old version that arrives late

    // Who
    public string playerCode = "";
    public string installId = "";
    public string gameVersion = "";
    public bool isTest; // played in the Unity Editor, or with the short test timer

    // When
    public string startedAt = ""; // the player's own clock
    public string endedAt = "";
    public string utcOffset = "";

    // The plan
    public int focusMinutes;
    public int breakMinutes;
    public int plannedCycles;

    // What happened
    public string status = "";
    public int completedCycles;
    public double focusedSeconds; // double, because a float would show up as 85.6999969 in the sheet
    public double distractedSeconds;
    public double breakSeconds;
    public double focusPercent;
    public double longestFocusSeconds;
    public int distractionCount;
    public List<DistractionRecord> distractions = new List<DistractionRecord>();

    // The game
    public string level = "";
    public string hero = "";
    public string hat = "";
    public List<string> ducks = new List<string>();
    public int hordesReached;
    public int bossesBeaten;
}

[Serializable]
public class DistractionRecord
{
    public string startedAt = "";
    public double minutesIntoSession; // pauses don't count
    public int cycle;
    public double seconds;
    public string reason = "";
}
