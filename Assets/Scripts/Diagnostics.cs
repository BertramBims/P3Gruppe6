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

    // Browsers: for these we also look at the active tab's title (it's the window title).
    private static readonly HashSet<string> _browsers = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "chrome", "msedge", "firefox", "opera", "brave", "vivaldi"
    };

    // The score our game reads: 0 = focused, 1 = distracted
    public float currentDistractionScore { get; private set; }

    // What the player is distracted by, for notifications: a site ("YouTube") or an app ("discord").
    // Empty while not distracted.
    public string currentDistractionLabel { get; private set; } = "";

    // True when the distraction is a browser tab rather than a whole app.
    public bool currentDistractionIsWebsite { get; private set; }

    // How long before an unverified app counts as distraction (seconds)
    [SerializeField] private float _gracePeriod = 3f;

    [Header("Websites (only checked when a browser is an approved app)")]
    [Tooltip("Tab titles containing any of these count as distracted, unless the player allowed that site.")]
    [SerializeField] private List<string> _blockedSites = new List<string>
    {
        "YouTube", "Netflix", "Twitch", "Reddit", "Instagram", "TikTok", "Facebook",
        "Twitter", " / X", "Disney+", "HBO Max", "Prime Video", "Pinterest", "9GAG", "Tumblr"
    };

    [Tooltip("If on, ONLY tabs matching the player's approved sites count as focused. " +
             "If off, the approved sites just make exceptions to the blocklist.")]
    [SerializeField] private bool _strictBrowserMode = false;

    // This game's own process ("P3Gruppe6" in a build, "Unity" in the Editor).
    private static string _ownProcessName;
    private static string OwnProcessName =>
        _ownProcessName ??= Process.GetCurrentProcess().ProcessName;

    // Sites the player approved in the setup menu (matched against tab titles).
    private readonly List<string> _approvedSites = new List<string>();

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

    // --- Websites ---

    /// <summary>Sites the player is allowed to use, matched (case-insensitive) against tab titles.</summary>
    public void SetApprovedSites(IEnumerable<string> sites)
    {
        _approvedSites.Clear();
        foreach (string site in sites)
        {
            string s = site?.Trim();
            if (!string.IsNullOrEmpty(s))
                _approvedSites.Add(s);
        }
    }

    public static bool IsBrowser(string processName) => _browsers.Contains(processName);

    /// <summary>
    /// Decides whether the active browser tab is distracting. Returns a label for notifications, or "" if it's fine.
    /// </summary>
    private string CheckBrowserTab(string title)
    {
        if (string.IsNullOrEmpty(title))
            return "";

        // The player's own approved sites always win.
        if (FindMatch(title, _approvedSites) != null)
            return "";

        if (_strictBrowserMode)
            return TabName(title);

        string blocked = FindMatch(title, _blockedSites);
        return blocked != null ? blocked.Trim(' ', '/') : "";
    }

    private static string FindMatch(string title, List<string> keywords)
    {
        foreach (string keyword in keywords)
        {
            if (!string.IsNullOrWhiteSpace(keyword) &&
                title.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                return keyword;
        }
        return null;
    }

    // "Some page - Google Chrome" -> "Some page"
    private static string TabName(string title)
    {
        int cut = title.IndexOf(" - ", StringComparison.Ordinal);
        if (cut < 0) cut = title.IndexOf(" — ", StringComparison.Ordinal); // Firefox uses an em dash
        string name = cut > 0 ? title.Substring(0, cut) : title;
        return name.Length > 40 ? name.Substring(0, 40) + "..." : name;
    }

    void Update()
    {
        string current = GetForegroundProcessName();

        // What (if anything) is distracting right now: an unapproved app, or a bad tab in an approved browser.
        string label = "";
        bool isWebsite = false;
        // The game itself (e.g. after clicking or dragging the mini window) never counts as a distraction.
        if (string.Equals(current, OwnProcessName, StringComparison.OrdinalIgnoreCase))
            current = "";

        if (!string.IsNullOrEmpty(current))
        {
            if (!_verifiedApps.Contains(current))
            {
                label = current;
            }
            else if (IsBrowser(current))
            {
                label = CheckBrowserTab(GetForegroundWindowTitle());
                isWebsite = label.Length > 0;
            }
        }

        // Switching app OR switching between a fine and a distracting tab restarts the grace period.
        string context = current + "|" + label;
        if (context != _lastApp)
        {
            _lastApp = context;
            _appSwitchTime = Time.time;
        }

        float timeInContext = Time.time - _appSwitchTime;

        if (label.Length == 0 || timeInContext < _gracePeriod)
        {
            currentDistractionScore = 0f;
            currentDistractionLabel = "";
            currentDistractionIsWebsite = false;
        }
        else
        {
            currentDistractionIsWebsite = isWebsite;
            // Past the grace period = distracted.
            // Ramp from 0 to 1 over a few seconds so it's not a hard jump.
            currentDistractionScore = Mathf.Clamp01((timeInContext - _gracePeriod) / 3f);
            currentDistractionLabel = label;
        }
    }
}
