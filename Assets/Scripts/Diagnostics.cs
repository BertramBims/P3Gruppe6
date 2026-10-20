using UnityEngine;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System;
using System.Collections.Generic;

public class Diagnostics : MonoBehaviour
{
    private string _lastApp = "";
    private float _appSwitchTime = 0f;
    private bool _reportedForThisApp = false;

    // Verified apps system
    private HashSet<string> _verifiedApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    // System apps
    private static readonly HashSet<string> _knownApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "chrome", "msedge", "firefox", "opera", "brave",
        "winword", "excel", "powerpnt", "outlook", "onenote",
        "code", "visualstudio", "rider",
        "discord", "slack", "teams", "zoom", "skype",
        "spotify", "vlc", "notepad", "notepad++", "explorer",
        "photoshop", "illustrator", "premiere", "afterfx",
        "unity", "unreal", "godot", "blender",
        "steam", "epicgameslauncher", "goggalaxy",
        "obs64", "obs32", "audacity", "paint", "calculator"
    };

    // The score our game reads: 0 = focused, 1 = distracted
    public float currentDistractionScore { get; private set; }

    // How long before an unverified app counts as distraction (seconds)
    [SerializeField] private float _gracePeriod = 3f;

    // Win32 API imports
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport ("user32.dll")]
    private static extern bool GetWindowRect(int hWnd, out RECT rect);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    // --- Public API we'll use from our game logic ---

    public string[] GetAllRunningProcesses()
{
    Process[] procs = Process.GetProcesses();
    List<string> names = new List<string>();
    HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    foreach (Process proc in procs)
    {
        string name = proc.ProcessName;
        if (!_knownApps.Contains(name)) continue;   // only show known apps
        if (!seen.Add(name)) continue;

        try
        {
            if (string.IsNullOrEmpty(proc.MainWindowTitle)) continue;
        }
        catch { continue; }

        names.Add(name);
    }

    return names.ToArray();
}


    public void VerifyCurrentApp()
    {
        string app = GetForegroundProcessName();
        if (string.IsNullOrEmpty(app)) return;

        _verifiedApps.Add(app);
        UnityEngine.Debug.Log($"Verified {app} as a good app.");
    }

    public void SetVerifiedApps(IEnumerable<string> apps)
    {
        _verifiedApps.Clear();
        foreach(var app in apps)
        {
            if (!string.IsNullOrEmpty(app))
                _verifiedApps.Add(app);
        }
    }
    
    public bool IsCurrentAppVerified()
    {
        string app = GetForegroundProcessName();
        return !string.IsNullOrEmpty(app) && _verifiedApps.Contains(app);
    }

    public string[] GetVerifiedApps()
    {
        return new List<string>(_verifiedApps).ToArray();
    }

    public void ClearVerifiedApps()
    {
        _verifiedApps.Clear();
    }

    public string GetForegroundWindowTitle()
    {
        IntPtr hWnd = GetForegroundWindow();
        if (hWnd == IntPtr.Zero) return "";

        int length = GetWindowTextLength(hWnd);
        StringBuilder sb = new StringBuilder(length + 1);
        GetWindowText(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    public string GetForegroundProcessName()
    {
        IntPtr hWnd = GetForegroundWindow();
        if (hWnd == IntPtr.Zero) return "";

        GetWindowThreadProcessId (hWnd, out uint pid);
        try
        {
            Process proc = Process.GetProcessById((int)pid);
            return proc.ProcessName;
        }
        catch
        {
            return ""; // process may have exited between calls
        }
    }

    public bool IsForegroundApp(string processName)
    {
        return string.Equals(
            GetForegroundProcessName(),
            processName,
            StringComparison.OrdinalIgnoreCase);
    }

    public bool DidSwitchWindow()
    {
        IntPtr current = GetForegroundWindow();
        bool changed = current != _lastForeground;
        _lastForeground = current;
        return changed;
    }

    private IntPtr _lastForeground = IntPtr.Zero;

    // --- Example usage in Update ---
    void Update()
    {
        string current = GetForegroundProcessName();

        // Detect a switch
        if (current != _lastApp)
        {
            _lastApp = current;
            _appSwitchTime = Time.time;   // reset the timer
            _reportedForThisApp = false;   // reset here
        }

        // How long have we been in this app?
        float timeInApp = Time.time - _appSwitchTime;

        // Compute distraction score
        if (string.IsNullOrEmpty(current))
        {
            currentDistractionScore = 0f;
        } else if (_verifiedApps.Contains(current))
        {
            currentDistractionScore = 0f;
        } else if (timeInApp < _gracePeriod)
        {
            currentDistractionScore = 0f;
        } else
        {
            // Unverified app, past the grace period = distracted
            // Ramp from 0 to 1 over a few seconds so it's not a hard jump
            float ramp = Mathf.Clamp01((timeInApp - _gracePeriod) / 3f);
            currentDistractionScore = ramp;
        }

        // Optional: log once per visit to an unverified app
        if (!_reportedForThisApp && timeInApp > _gracePeriod && !_verifiedApps.Contains(current))
        {
            string title = GetForegroundWindowTitle();
            //UnityEngine.Debug.Log($"Unverified app: {current} | {title} | score {currentDistractionScore:F2}");
            _reportedForThisApp = true;
        }
    }
}
