using UnityEngine;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System;

public class Diagnostics : MonoBehaviour
{
    private string _lastApp = "";
    private float _appSwitchTime = 0f;
    private bool _reportedForThisApp = false;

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

    public string[] GetAllRunningProcesses()
    {
        Process[] procs = Process.GetProcesses();
        string[] names = new string[procs.Length];
        for (int i = 0; i < procs.Length; i++)
            names[i] = procs[i].ProcessName;
        return names;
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

        // Only report once the user has STAYED in the app for a while
        if (timeInApp > 5f && !_reportedForThisApp)
        {
            string title = GetForegroundWindowTitle();
            UnityEngine.Debug.Log($"In app: {current} | {title} | for {timeInApp:F1}s");

            // TODO: raise your procrastination score here if it's a distracting app
            _reportedForThisApp = true;
        }
    }
    
}
