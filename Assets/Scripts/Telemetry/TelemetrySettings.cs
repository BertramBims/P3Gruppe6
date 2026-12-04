using UnityEngine;

/// <summary>Where the playtest data is sent. See Telemetry/README.md for how to get the link.</summary>
[CreateAssetMenu(fileName = "TelemetrySettings", menuName = "Telemetry/Settings")]
public class TelemetrySettings : ScriptableObject
{
    [Tooltip("The web app link from Google Apps Script. It ends with /exec. Empty = the data is only saved on the player's PC.")]
    [SerializeField] private string sheetUrl = "";

    public string SheetUrl => sheetUrl.Trim();
}
