using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// "Mini mode": shrinks the game into a small borderless window that stays on top of every other
/// window, so the player can watch the battle while working. Drag it anywhere with the mouse.
///
/// The window tricks use the Win32 API, so they only work in a Windows BUILD. In the Editor only the
/// UI switches over (useful for testing the layout).
/// </summary>
public class MiniModeController : MonoBehaviour
{
    [Header("Mini window")]
    [SerializeField] private int _miniWidth = 480;
    [SerializeField] private int _miniHeight = 300;
    [Tooltip("Distance from the screen edge (pixels) the first time the mini window appears.")]
    [SerializeField] private int _screenMargin = 24;
    [Tooltip("Lower frame rate in mini mode to save CPU while the player works. 0 = unchanged.")]
    [SerializeField] private int _miniFrameRate = 30;

    [Header("UI")]
    [Tooltip("The button that enters mini mode. Shown automatically only while a session is running.")]
    [SerializeField] private GameObject _miniButton;
    [Tooltip("Full-size UI hidden while in mini mode.")]
    [SerializeField] private GameObject[] _hideInMiniMode;
    [SerializeField] private GameObject _miniHud;
    [Tooltip("Red frame around the mini window that pulses while the ducks are stopped.")]
    [SerializeField] private CanvasGroup _distractionBorder;
    [Tooltip("Compact reminder text used instead of the big DistractedText while in mini mode.")]
    [SerializeField] private TMPro.TMP_Text _miniReminderText;
    [Tooltip("Dark banner behind the compact reminder text.")]
    [SerializeField] private GameObject _miniReminderBanner;

    [Header("References")]
    [SerializeField] private AttentionReminder _reminder;
    [SerializeField] private CombatManager _combat;
    [SerializeField] private SetupMenu _setupMenu;

    public bool IsMini { get; private set; }

    // State to restore when leaving mini mode.
    private bool[] _wasActive;
    private TMPro.TMP_Text _fullReminderText;
    private int _prevFrameRate;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    private FullScreenMode _prevMode;
    private int _prevWidth, _prevHeight;
#endif

#pragma warning disable 0414 // only read in Windows builds
    private bool _dragging;
#pragma warning restore 0414

    // Where the player last dragged the mini window (kept for the rest of the run).
    private static bool _hasSavedPos;
    private static int _savedX, _savedY;

    private void OnEnable()
    {
        if (_setupMenu != null) _setupMenu.OnSessionComplete += HandleSessionComplete;
    }

    private void OnDisable()
    {
        if (_setupMenu != null) _setupMenu.OnSessionComplete -= HandleSessionComplete;
    }

    private void OnApplicationQuit()
    {
        // Never leave a borderless always-on-top window behind.
        if (IsMini) ExitMiniMode();
    }

    // Hooked to the "Mini mode" / "Expand" buttons.
    public void ToggleMiniMode()
    {
        if (IsMini) ExitMiniMode();
        else EnterMiniMode();
    }

    public void EnterMiniMode()
    {
        if (IsMini) return;
        IsMini = true;

        // Swap the UI.
        _wasActive = new bool[_hideInMiniMode.Length];
        for (int i = 0; i < _hideInMiniMode.Length; i++)
        {
            if (_hideInMiniMode[i] == null) continue;
            _wasActive[i] = _hideInMiniMode[i].activeSelf;
            _hideInMiniMode[i].SetActive(false);
        }
        if (_miniHud != null) _miniHud.SetActive(true);

        // The reminder keeps its logic (delay, message, quack) but writes to the compact text.
        if (_reminder != null && _miniReminderText != null)
        {
            _fullReminderText = _reminder.reminderText;
            bool showing = _fullReminderText != null && _fullReminderText.gameObject.activeSelf;
            if (_fullReminderText != null) _fullReminderText.gameObject.SetActive(false);

            _miniReminderText.text = _fullReminderText != null ? _fullReminderText.text : "";
            _miniReminderText.gameObject.SetActive(showing);
            _reminder.reminderText = _miniReminderText;
        }

        _prevFrameRate = Application.targetFrameRate;
        if (_miniFrameRate > 0) Application.targetFrameRate = _miniFrameRate;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        StopAllCoroutines(); // in case a restore from a moment ago is still running

        _prevMode = Screen.fullScreenMode;
        _prevWidth = Screen.width;
        _prevHeight = Screen.height;

        // Remember the real window (style, position and size) BEFORE touching it, so EXPAND can put
        // it back exactly. Screen.SetResolution alone doesn't reliably resize it back afterwards.
        _hwnd = FindOwnWindow();
        _hasPrevRect = _hwnd != IntPtr.Zero && GetWindowRect(_hwnd, out _prevRect);
        _originalStyle = _hwnd != IntPtr.Zero ? GetStyle(_hwnd) : IntPtr.Zero;

        Screen.SetResolution(_miniWidth, _miniHeight, FullScreenMode.Windowed);
        StartCoroutine(MakeWindowMini());
#else
        Debug.Log("MiniModeController: shrinking the window only works in a Windows build. Showing the mini UI only.");
#endif
    }

    public void ExitMiniMode()
    {
        if (!IsMini) return;
        IsMini = false;
        _dragging = false;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        RestoreWindow();
#endif

        Application.targetFrameRate = _prevFrameRate;

        // Give the reminder its big text back.
        if (_reminder != null && _fullReminderText != null)
        {
            bool showing = _miniReminderText != null && _miniReminderText.gameObject.activeSelf;
            if (_miniReminderText != null) _miniReminderText.gameObject.SetActive(false);

            _fullReminderText.text = _miniReminderText != null ? _miniReminderText.text : _fullReminderText.text;
            _fullReminderText.gameObject.SetActive(showing);
            _reminder.reminderText = _fullReminderText;
        }

        if (_miniHud != null) _miniHud.SetActive(false);
        for (int i = 0; i < _hideInMiniMode.Length; i++)
        {
            if (_hideInMiniMode[i] != null && _wasActive != null && _wasActive[i])
                _hideInMiniMode[i].SetActive(true);
        }
    }

    private void HandleSessionComplete()
    {
        // The session-done menu needs the full window.
        ExitMiniMode();
    }

    private void Update()
    {
        // The "Mini mode" button only makes sense while a session is running (focus block or break).
        if (_miniButton != null)
        {
            bool sessionActive = (_combat != null && _combat.IsRunning) || SetupMenu.IsOnBreak;
            bool show = !IsMini && sessionActive;
            if (_miniButton.activeSelf != show) _miniButton.SetActive(show);
        }

        if (!IsMini) return;

        // Red frame pulses while the ducks are stopped.
        if (_distractionBorder != null)
        {
            bool distracted = _combat != null && _combat.IsRunning && _combat.IsDistracted;
            _distractionBorder.alpha = distracted
                ? 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 6f)
                : 0f;
        }

        // The banner follows the reminder text on and off.
        if (_miniReminderBanner != null && _miniReminderText != null)
            _miniReminderBanner.SetActive(_miniReminderText.gameObject.activeSelf);

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        UpdateDrag();
#endif
    }

    // ------------------------------------------------------------------ Win32

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    private IntPtr _hwnd;
    private IntPtr _originalStyle;
    private RECT _prevRect;
    private bool _hasPrevRect;
    private int _dragOffsetX, _dragOffsetY;

    private IEnumerator MakeWindowMini()
    {
        // SetResolution is applied at the end of the frame, and Unity resets the window style when it does.
        // Wait for that before changing the window ourselves.
        yield return null;
        yield return null;

        if (!IsMini) yield break;

        if (_hwnd == IntPtr.Zero) _hwnd = FindOwnWindow();
        if (_hwnd == IntPtr.Zero)
        {
            Debug.LogWarning("MiniModeController: couldn't find the game window.");
            yield break;
        }

        // The window style the full-size window had (saved in EnterMiniMode) is what we restore later.
        long style = GetStyle(_hwnd).ToInt64();
        style &= ~(WS_CAPTION | WS_THICKFRAME | WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX);
        style |= WS_POPUP;
        SetStyle(_hwnd, new IntPtr(style));

        int x, y;
        if (_hasSavedPos)
        {
            x = _savedX;
            y = _savedY;
        }
        else
        {
            // Bottom-right corner of the work area (the screen minus the taskbar).
            RECT work;
            SystemParametersInfo(SPI_GETWORKAREA, 0, out work, 0);
            x = work.Right - _miniWidth - _screenMargin;
            y = work.Bottom - _miniHeight - _screenMargin;
        }

        SetWindowPos(_hwnd, HWND_TOPMOST, x, y, _miniWidth, _miniHeight, SWP_FRAMECHANGED | SWP_SHOWWINDOW);
    }

    private void RestoreWindow()
    {
        StopAllCoroutines();

        if (_hwnd != IntPtr.Zero)
        {
            // Put the original frame back and drop "always on top" right away...
            if (_originalStyle != IntPtr.Zero)
                SetStyle(_hwnd, _originalStyle);

            PutBackPreviousRect();
        }

        // ...then tell Unity the size too, so its own idea of the resolution matches the window.
        Screen.SetResolution(_prevWidth, _prevHeight, _prevMode);

        if (isActiveAndEnabled)
            StartCoroutine(CheckRestored());
    }

    private void PutBackPreviousRect()
    {
        if (_hasPrevRect && _prevMode == FullScreenMode.Windowed)
        {
            SetWindowPos(_hwnd, HWND_NOTOPMOST, _prevRect.Left, _prevRect.Top,
                _prevRect.Right - _prevRect.Left, _prevRect.Bottom - _prevRect.Top,
                SWP_FRAMECHANGED | SWP_SHOWWINDOW);
        }
        else
        {
            SetWindowPos(_hwnd, HWND_NOTOPMOST, 0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_FRAMECHANGED | SWP_SHOWWINDOW);
        }
    }

    private IEnumerator CheckRestored()
    {
        // SetResolution is applied at the end of the frame and can undo our resize; check a couple of frames later.
        yield return null;
        yield return null;

        if (IsMini || _hwnd == IntPtr.Zero) yield break;

        if (Screen.width != _prevWidth || Screen.height != _prevHeight)
        {
            if (_originalStyle != IntPtr.Zero)
                SetStyle(_hwnd, _originalStyle);

            PutBackPreviousRect();
            Screen.SetResolution(_prevWidth, _prevHeight, _prevMode);
        }
    }

    private void UpdateDrag()
    {
        if (_hwnd == IntPtr.Zero) return;

        // Start dragging on a click that isn't on a button.
        Mouse mouse = Mouse.current;
        if (!_dragging && mouse != null && mouse.leftButton.wasPressedThisFrame &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
        {
            GetCursorPos(out POINT cursor);
            GetWindowRect(_hwnd, out RECT rect);
            _dragOffsetX = cursor.X - rect.Left;
            _dragOffsetY = cursor.Y - rect.Top;
            _dragging = true;
        }

        if (!_dragging) return;

        // GetAsyncKeyState/GetCursorPos are global, so the drag keeps working even when the
        // cursor moves faster than the window and leaves it.
        if ((GetAsyncKeyState(VK_LBUTTON) & 0x8000) == 0)
        {
            _dragging = false;
            GetWindowRect(_hwnd, out RECT rect);
            _savedX = rect.Left;
            _savedY = rect.Top;
            _hasSavedPos = true;
            return;
        }

        GetCursorPos(out POINT p);
        SetWindowPos(_hwnd, IntPtr.Zero, p.X - _dragOffsetX, p.Y - _dragOffsetY, 0, 0,
            SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
    }

    private static IntPtr FindOwnWindow()
    {
        uint pid = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        IntPtr found = IntPtr.Zero;

        EnumWindows((hWnd, lParam) =>
        {
            GetWindowThreadProcessId(hWnd, out uint windowPid);
            if (windowPid != pid || !IsWindowVisible(hWnd)) return true;

            var cls = new System.Text.StringBuilder(64);
            GetClassName(hWnd, cls, cls.Capacity);
            if (cls.ToString() == "UnityWndClass")
            {
                found = hWnd;
                return false; // stop
            }
            return true;
        }, IntPtr.Zero);

        return found;
    }

    private static IntPtr GetStyle(IntPtr hWnd) =>
        IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, GWL_STYLE) : new IntPtr(GetWindowLong32(hWnd, GWL_STYLE));

    private static void SetStyle(IntPtr hWnd, IntPtr style)
    {
        if (IntPtr.Size == 8) SetWindowLongPtr64(hWnd, GWL_STYLE, style);
        else SetWindowLong32(hWnd, GWL_STYLE, style.ToInt32());
    }

    private const int GWL_STYLE = -16;
    private const long WS_POPUP = 0x80000000L;
    private const long WS_CAPTION = 0x00C00000L;
    private const long WS_THICKFRAME = 0x00040000L;
    private const long WS_SYSMENU = 0x00080000L;
    private const long WS_MINIMIZEBOX = 0x00020000L;
    private const long WS_MAXIMIZEBOX = 0x00010000L;

    private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
    private const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOZORDER = 0x0004,
                       SWP_NOACTIVATE = 0x0010, SWP_FRAMECHANGED = 0x0020, SWP_SHOWWINDOW = 0x0040;
    private const uint SPI_GETWORKAREA = 0x0030;
    private const int VK_LBUTTON = 0x01;

    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder s, int max);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")] private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int index);
    [DllImport("user32.dll", EntryPoint = "GetWindowLong")] private static extern int GetWindowLong32(IntPtr hWnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")] private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int index, IntPtr value);
    [DllImport("user32.dll", EntryPoint = "SetWindowLong")] private static extern int SetWindowLong32(IntPtr hWnd, int index, int value);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int w, int h, uint flags);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] private static extern bool SystemParametersInfo(uint action, uint param, out RECT rect, uint winIni);
#endif
}
