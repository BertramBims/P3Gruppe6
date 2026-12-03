using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Matches the sky and the sun to the player's real-world time of day.
/// It calculates where the real sun is (from the computer's clock, the date and a location), then:
///   - picks a Sunrise / Day / Sunset / Night skybox,
///   - points the directional light like the real sun (or a moon at night),
///   - fades light colour, light intensity and ambient light to match.
/// Put it on any object in the battle scene, e.g. the Directional Light.
/// </summary>
public class DayNightCycle : MonoBehaviour
{
    public enum Phase { Night, Sunrise, Day, Sunset }

    [Header("Location (used for real sunrise/sunset times)")]
    [Tooltip("Degrees north. Default: Aalborg, Denmark.")]
    [SerializeField, Range(-90f, 90f)] private float _latitude = 57.05f;
    [Tooltip("Degrees east. Default: Aalborg, Denmark.")]
    [SerializeField, Range(-180f, 180f)] private float _longitude = 9.92f;

    [Header("Testing")]
    [Tooltip("Off = use this fake hour instead of the real clock (handy for testing in the Editor).")]
    [SerializeField] private bool _useRealTime = true;
    [SerializeField, Range(0f, 24f)] private float _testHour = 12f;

    [Header("Skyboxes")]
    [SerializeField] private Material _sunriseSkybox;
    [SerializeField] private Material _daySkybox;
    [SerializeField] private Material _sunsetSkybox;
    [SerializeField] private Material _nightSkybox;
    [Tooltip("Sun height (degrees) below which the Sunrise/Sunset sky is used. " +
             "Keep it low: in a Danish winter the sun only reaches ~12° at noon.")]
    [SerializeField, Range(0f, 15f)] private float _twilightTop = 4f;
    [Tooltip("Seconds for the old sky to fade out and the new one to fade in when the phase changes.")]
    [SerializeField, Min(0f)] private float _skyFadeSeconds = 2f;

    [Header("Distance haze")]
    [Tooltip("Colour that far-away ground and water fade into. Should match the sky just above the horizon. " +
             "How thick the haze is: Window > Rendering > Lighting > Environment > Fog > Density.")]
    [SerializeField] private Color _sunriseHaze = new Color(0.80f, 0.72f, 0.50f);
    [SerializeField] private Color _dayHaze = new Color(0.64f, 0.88f, 0.97f);
    [SerializeField] private Color _sunsetHaze = new Color(0.90f, 0.52f, 0.28f);
    [SerializeField] private Color _nightHaze = new Color(0.07f, 0.17f, 0.38f);

    [Header("Sun / moon light")]
    [SerializeField] private Light _light;
    [SerializeField] private float _dayIntensity = 1.1f;
    [SerializeField] private float _nightIntensity = 0.25f;
    [Tooltip("Sun colour from low on the horizon (left) to high in the sky (right).")]
    [SerializeField] private Gradient _sunColor = DefaultSunGradient();
    [SerializeField] private Color _moonColor = new Color(0.55f, 0.65f, 1f);
    [Tooltip("Where the moonlight comes from at night (x = height in degrees, y = direction).")]
    [SerializeField] private Vector2 _moonAngles = new Vector2(40f, 150f);
    [Tooltip("The sun's light never comes from lower than this, so shadows don't stretch across the whole map.")]
    [SerializeField, Range(0f, 45f)] private float _minSunHeight = 12f;

    [Header("Ambient light")]
    [SerializeField] private float _dayAmbient = 1f;
    [SerializeField] private float _nightAmbient = 0.45f;
    [Tooltip("How strongly water and shiny things mirror the sky at night. 1 = as strong as by day.")]
    [SerializeField, Range(0f, 1f)] private float _nightReflections = 0.45f;

    [Tooltip("Seconds between updates. The sun moves slowly, so this doesn't need to be often.")]
    [SerializeField, Min(0.1f)] private float _updateInterval = 5f;

    public Phase CurrentPhase { get; private set; }
    public float SunElevation { get; private set; }

    private static readonly int ExposureId = Shader.PropertyToID("_Exposure");

    private Material _skyInstance;
    private Material _skySource;
    private float _skyBaseExposure = 1f;
    private Color _hazeColor;
    private Coroutine _fade;
    private bool _hasPhase;

    private void Start()
    {
        if (_light == null) _light = RenderSettings.sun;
        StartCoroutine(UpdateLoop());
    }

    private void OnDestroy()
    {
        if (_skyInstance != null) Destroy(_skyInstance);
    }

    private IEnumerator UpdateLoop()
    {
        while (true)
        {
            Apply(CurrentLocalTime());
            yield return new WaitForSecondsRealtime(_updateInterval);
        }
    }

    private DateTime CurrentLocalTime()
    {
        DateTime now = DateTime.Now;
        if (_useRealTime) return now;

        return now.Date.AddHours(Mathf.Clamp(_testHour, 0f, 23.999f));
    }

    // ------------------------------------------------------------------ main update

    public void Apply(DateTime localTime)
    {
        SolarPosition(localTime, _latitude, _longitude, out float elevation, out float azimuth);
        SunElevation = elevation;

        // Phase from the sun's real height: below -6° is night (end of civil twilight),
        // up to _twilightTop above the horizon counts as sunrise / sunset.
        Phase phase;
        if (elevation < -6f) phase = Phase.Night;
        else if (elevation < _twilightTop) phase = localTime.Hour < 12 ? Phase.Sunrise : Phase.Sunset;
        else phase = Phase.Day;

        if (!_hasPhase || phase != CurrentPhase)
        {
            CurrentPhase = phase;
            SetSkybox(SkyboxFor(phase), HazeFor(phase), _hasPhase ? _skyFadeSeconds : 0f);
            _hasPhase = true;
        }

        UpdateLight(elevation, azimuth);
    }

    private void UpdateLight(float elevation, float azimuth)
    {
        // 0 = full night, 1 = full day, blending through twilight (-6° .. +10°).
        float day = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-6f, _twilightTop + 4f, elevation));

        RenderSettings.ambientIntensity = Mathf.Lerp(_nightAmbient, _dayAmbient, day);
        RenderSettings.reflectionIntensity = Mathf.Lerp(_nightReflections, 1f, day);

        if (_light == null) return;

        if (elevation > -3f)
        {
            // Sun: shines FROM its azimuth, so the light points the opposite way.
            float height = Mathf.Max(elevation, _minSunHeight);
            _light.transform.rotation = Quaternion.Euler(height, azimuth + 180f, 0f);
            _light.color = _sunColor.Evaluate(Mathf.InverseLerp(0f, 25f, elevation));
            _light.intensity = Mathf.Lerp(_nightIntensity, _dayIntensity, day);
        }
        else
        {
            // Moon: soft, bluish, from a fixed direction.
            _light.transform.rotation = Quaternion.Euler(_moonAngles.x, _moonAngles.y, 0f);
            _light.color = _moonColor;
            _light.intensity = _nightIntensity;
        }
    }

    // ------------------------------------------------------------------ skybox

    private Material SkyboxFor(Phase phase)
    {
        Material m = phase switch
        {
            Phase.Sunrise => _sunriseSkybox,
            Phase.Sunset => _sunsetSkybox,
            Phase.Night => _nightSkybox,
            _ => _daySkybox
        };
        return m != null ? m : _daySkybox;
    }

    private Color HazeFor(Phase phase)
    {
        return phase switch
        {
            Phase.Sunrise => _sunriseHaze,
            Phase.Sunset => _sunsetHaze,
            Phase.Night => _nightHaze,
            _ => _dayHaze
        };
    }

    private void SetSkybox(Material source, Color haze, float fadeSeconds)
    {
        if (source == null || source == _skySource) return;

        if (_fade != null) StopCoroutine(_fade);
        _fade = StartCoroutine(FadeSkybox(source, haze, fadeSeconds));
    }

    private IEnumerator FadeSkybox(Material source, Color haze, float seconds)
    {
        float half = seconds * 0.5f;

        // Fade the current sky out...
        if (_skyInstance != null && half > 0f)
            yield return FadeExposure(_skyBaseExposure, 0.05f, half);

        // ...swap to a copy of the new one (so the material asset itself is never changed)...
        if (_skyInstance != null) Destroy(_skyInstance);
        _skySource = source;
        _hazeColor = haze;
        _skyInstance = new Material(source);
        _skyBaseExposure = _skyInstance.HasProperty(ExposureId) ? _skyInstance.GetFloat(ExposureId) : 1f;
        RenderSettings.skybox = _skyInstance;

        // ...and fade it in.
        if (half > 0f) yield return FadeExposure(0.05f, _skyBaseExposure, half);
        else SetExposure(_skyBaseExposure);

        // Ambient light and reflections come from the sky, so recalculate them.
        DynamicGI.UpdateEnvironment();
        _fade = null;
    }

    private IEnumerator FadeExposure(float from, float to, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            SetExposure(Mathf.Lerp(from, to, t / seconds));
            yield return null;
        }
        SetExposure(to);
    }

    private void SetExposure(float value)
    {
        if (_skyInstance != null && _skyInstance.HasProperty(ExposureId))
            _skyInstance.SetFloat(ExposureId, value);

        // The haze has to dim together with the sky, or the horizon would glow during a fade.
        float brightness = _skyBaseExposure > 0f ? value / _skyBaseExposure : 1f;
        RenderSettings.fogColor = (_hazeColor.linear * brightness).gamma;
    }

    // ------------------------------------------------------------------ sun maths (NOAA approximation)

    /// <summary>Real sun height above the horizon and compass direction (both in degrees) for a local time.</summary>
    public static void SolarPosition(DateTime localTime, float latitude, float longitude, out float elevation, out float azimuth)
    {
        double utcOffsetHours = TimeZoneInfo.Local.GetUtcOffset(localTime).TotalHours;
        double hour = localTime.Hour + localTime.Minute / 60.0 + localTime.Second / 3600.0;

        double gamma = 2.0 * Math.PI / 365.0 * (localTime.DayOfYear - 1 + (hour - 12.0) / 24.0);

        double eqTime = 229.18 * (0.000075 + 0.001868 * Math.Cos(gamma) - 0.032077 * Math.Sin(gamma)
                         - 0.014615 * Math.Cos(2 * gamma) - 0.040849 * Math.Sin(2 * gamma));

        double decl = 0.006918 - 0.399912 * Math.Cos(gamma) + 0.070257 * Math.Sin(gamma)
                      - 0.006758 * Math.Cos(2 * gamma) + 0.000907 * Math.Sin(2 * gamma)
                      - 0.002697 * Math.Cos(3 * gamma) + 0.00148 * Math.Sin(3 * gamma);

        double trueSolarMinutes = hour * 60.0 + eqTime + 4.0 * longitude - 60.0 * utcOffsetHours;
        double hourAngle = (trueSolarMinutes / 4.0 - 180.0) * Math.PI / 180.0;

        double lat = latitude * Math.PI / 180.0;
        double cosZenith = Math.Sin(lat) * Math.Sin(decl) + Math.Cos(lat) * Math.Cos(decl) * Math.Cos(hourAngle);
        cosZenith = Math.Max(-1.0, Math.Min(1.0, cosZenith));
        double zenith = Math.Acos(cosZenith);

        elevation = (float)(90.0 - zenith * 180.0 / Math.PI);

        // Azimuth: 0 = north, 90 = east, 180 = south.
        double az = Math.Atan2(Math.Sin(hourAngle),
                               Math.Cos(hourAngle) * Math.Sin(lat) - Math.Tan(decl) * Math.Cos(lat));
        azimuth = (float)((az * 180.0 / Math.PI + 180.0) % 360.0);
    }

    private static Gradient DefaultSunGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.55f, 0.3f), 0f),    // low: warm orange
                new GradientColorKey(new Color(1f, 0.85f, 0.65f), 0.35f),
                new GradientColorKey(new Color(1f, 0.96f, 0.84f), 1f)    // high: the scene's current sun colour
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return g;
    }

#if UNITY_EDITOR
    // Lets you drag the Test Hour slider in Play mode and see it update right away.
    private void OnValidate()
    {
        if (Application.isPlaying && isActiveAndEnabled && _hasPhase)
            Apply(CurrentLocalTime());
    }
#endif
}
