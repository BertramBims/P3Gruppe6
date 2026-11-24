using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Volume and resolution settings for the pause/settings panel.
/// Volume is the master volume for everything (AudioListener.volume) and is saved between sessions.
/// Unity itself remembers the window resolution between launches.
/// </summary>
public class GameSettings : MonoBehaviour
{
    private const string VolumeKey = "MasterVolume";

    [Header("Volume")]
    [SerializeField] private Slider _volumeSlider;
    [SerializeField] private TMP_Text _volumeText;

    [Header("Resolution")]
    [SerializeField] private TMP_Dropdown _resolutionDropdown;
    [Tooltip("Resolutions smaller than this are left out of the list.")]
    [SerializeField] private Vector2Int _minResolution = new Vector2Int(1024, 576);

    private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();

    // Apply the saved volume as soon as the game starts, in every scene, before any menu is opened.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySavedVolume()
    {
        AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
    }

    private void Awake()
    {
        if (_volumeSlider != null)
        {
            _volumeSlider.minValue = 0f;
            _volumeSlider.maxValue = 1f;
            _volumeSlider.wholeNumbers = false;
            _volumeSlider.SetValueWithoutNotify(AudioListener.volume);
            _volumeSlider.onValueChanged.AddListener(SetVolume);
            UpdateVolumeText(AudioListener.volume);
        }

        if (_resolutionDropdown != null)
        {
            FillResolutions();
            _resolutionDropdown.onValueChanged.AddListener(SetResolution);
        }
    }

    private void OnEnable()
    {
        // The panel is opened and closed a lot: show the current values each time.
        if (_volumeSlider != null)
        {
            _volumeSlider.SetValueWithoutNotify(AudioListener.volume);
            UpdateVolumeText(AudioListener.volume);
        }

        if (_resolutionDropdown != null && _resolutions.Count > 0)
            _resolutionDropdown.SetValueWithoutNotify(IndexOfCurrent());
    }

    private void OnDestroy()
    {
        if (_volumeSlider != null) _volumeSlider.onValueChanged.RemoveListener(SetVolume);
        if (_resolutionDropdown != null) _resolutionDropdown.onValueChanged.RemoveListener(SetResolution);
    }

    // ------------------------------------------------------------------ Volume

    public void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
        UpdateVolumeText(value);
    }

    private void UpdateVolumeText(float value)
    {
        if (_volumeText != null)
            _volumeText.text = value <= 0.001f ? "Muted" : Mathf.RoundToInt(value * 100f) + "%";
    }

    // ------------------------------------------------------------------ Resolution

    private void FillResolutions()
    {
        _resolutions.Clear();

        // Screen.resolutions lists every size at every refresh rate; keep each size once.
        foreach (Resolution r in Screen.resolutions)
        {
            var size = new Vector2Int(r.width, r.height);
            if (size.x < _minResolution.x || size.y < _minResolution.y) continue;
            if (!_resolutions.Contains(size)) _resolutions.Add(size);
        }

        // A resized window may not match any of the monitor's modes: keep it selectable too.
        var current = new Vector2Int(Screen.width, Screen.height);
        if (!_resolutions.Contains(current)) _resolutions.Add(current);

        _resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));

        var options = new List<string>();
        foreach (Vector2Int size in _resolutions)
            options.Add(size.x + " x " + size.y);

        _resolutionDropdown.ClearOptions();
        _resolutionDropdown.AddOptions(options);
        _resolutionDropdown.SetValueWithoutNotify(IndexOfCurrent());
        _resolutionDropdown.RefreshShownValue();
    }

    private int IndexOfCurrent()
    {
        int index = _resolutions.IndexOf(new Vector2Int(Screen.width, Screen.height));
        return index >= 0 ? index : _resolutions.Count - 1;
    }

    public void SetResolution(int index)
    {
        if (index < 0 || index >= _resolutions.Count) return;

        Vector2Int size = _resolutions[index];

        // Keep the current mode (windowed / fullscreen); only the size changes.
        Screen.SetResolution(size.x, size.y, Screen.fullScreenMode);
    }
}
