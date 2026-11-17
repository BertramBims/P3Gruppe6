using Mediapipe.Tasks.Vision.FaceLandmarker;
using Mediapipe.Tasks.Components.Containers;
using Mediapipe.Unity.Sample.FaceLandmarkDetection;
using UnityEngine;
using Mediapipe;

public class AttentionFaceLandmarkerRunner : FaceLandmarkerRunner
{
    // Read this from game logic each frame
    public AttentionReading Reading { get; private set; } = new AttentionReading();

    // The sample calls this every time landmarks are detected
    protected override void OnFaceLandmarkDetectionOutput(FaceLandmarkerResult result, Image image, long timestamp)
    {
        base.OnFaceLandmarkDetectionOutput(result, image, timestamp);

        if (result.faceLandmarks == null || result.faceLandmarks.Count == 0)
        {
            Reading = new AttentionReading { FacePresent = false };
            return;
        }

        Reading = ComputeReading(result.faceLandmarks[0]);

        //Debug.Log($"Down: {Reading.LookingDown:F2} | Turn: {Reading.HeadTurn:F2} | Size: {Reading.FaceSize:F2}");
    }

    private AttentionReading ComputeReading(NormalizedLandmarks lm)
    {
        var nose = lm.landmarks[1];
        var forehead = lm.landmarks[10];
        var chin = lm.landmarks[152];
        var leftCheek = lm.landmarks[234];
        var rightCheek = lm.landmarks[454];

        float faceCenterY = (forehead.y + chin.y) / 2f;
        float faceCenterX = (leftCheek.x + rightCheek.x) / 2f;

        float noseDrop = nose.y - faceCenterY;   // >0 = looking down
        float noseOffset = nose.x - faceCenterX; // |large| = turned sideways
        float faceWidth = Mathf.Abs(leftCheek.x - rightCheek.x);
        float faceHeight = Mathf.Abs(chin.y - forehead.y);

        // Scale-free versions: relative to the face's own size, so sitting
        // closer to or further from the webcam doesn't change them.
        float rawDrop = faceHeight > 0.001f ? noseDrop / faceHeight : 0f;
        float rawTurn = faceWidth > 0.001f ? noseOffset / faceWidth : 0f;

        float lookingDown, headTurn;
        if (IsCalibrated)
        {
            // Relative to this person's own "looking straight ahead" pose.
            lookingDown = Mathf.Clamp01((rawDrop - BaselineDrop) / _downRange);
            headTurn = Mathf.Clamp01(Mathf.Abs(rawTurn - BaselineTurn) / _turnRange);
        }
        else
        {
            // Uncalibrated fallback: the original hardcoded values.
            lookingDown = Mathf.Clamp01((noseDrop + 0.1f) / 0.25f);
            headTurn = Mathf.Clamp01(Mathf.Abs(noseOffset) / 0.15f);
        }

        if (_capturing)
        {
            lock (_sampleLock)
            {
                _dropSamples.Add(rawDrop);
                _turnSamples.Add(rawTurn);
            }
        }

        return new AttentionReading
        {
            FacePresent = true,
            LookingDown = lookingDown,
            HeadTurn = headTurn,
            FaceSize = faceWidth,
            NoseY = nose.y
        };
    }

    // ---------------- Calibration ----------------

    [Header("Calibration")]
    [Tooltip("How far (in face-heights) the nose can drop below the calibrated pose before LookingDown reaches 1.")]
    [SerializeField] private float _downRange = 0.28f;
    [Tooltip("How far (in face-widths) the nose can move sideways from the calibrated pose before HeadTurn reaches 1.")]
    [SerializeField] private float _turnRange = 0.4f;
    [SerializeField] private int _minSamples = 40;
    [Tooltip("Max spread of the captured values; above this the person moved too much.")]
    [SerializeField] private float _maxSpread = 0.06f;

    public bool IsCalibrated { get; private set; }
    public float BaselineDrop { get; private set; }
    public float BaselineTurn { get; private set; }

    private volatile bool _capturing;
    private readonly object _sampleLock = new object();
    private readonly System.Collections.Generic.List<float> _dropSamples = new System.Collections.Generic.List<float>();
    private readonly System.Collections.Generic.List<float> _turnSamples = new System.Collections.Generic.List<float>();

    public void BeginCalibrationCapture()
    {
        lock (_sampleLock)
        {
            _dropSamples.Clear();
            _turnSamples.Clear();
        }
        _capturing = true;
    }

    /// <summary>Stops capturing and, if the data is good, stores the new baseline.</summary>
    public bool EndCalibrationCapture()
    {
        _capturing = false;

        float[] drops, turns;
        lock (_sampleLock)
        {
            drops = _dropSamples.ToArray();
            turns = _turnSamples.ToArray();
        }

        if (drops.Length < _minSamples)
            return false;

        if (Spread(drops) > _maxSpread || Spread(turns) > _maxSpread)
            return false;

        BaselineDrop = Median(drops);
        BaselineTurn = Median(turns);
        IsCalibrated = true;

        Debug.Log($"Face calibrated: drop {BaselineDrop:F3}, turn {BaselineTurn:F3} ({drops.Length} samples)");
        return true;
    }

    // Distance between the 10th and 90th percentile: ignores a blink or two.
    private static float Spread(float[] values)
    {
        float[] sorted = (float[])values.Clone();
        System.Array.Sort(sorted);
        return sorted[(int)(sorted.Length * 0.9f)] - sorted[(int)(sorted.Length * 0.1f)];
    }

    private static float Median(float[] values)
    {
        float[] sorted = (float[])values.Clone();
        System.Array.Sort(sorted);
        return sorted[sorted.Length / 2];
    }
}

public class AttentionReading
{
    public bool FacePresent;
    public float LookingDown;  // 0-1, how much they're looking down
    public float HeadTurn;     // 0-1, how far the ehad is turned
    public float FaceSize;     // ~0.2-0.4 when close, smaller when far
    public float NoseY;        // raw nose position, for debuging
}

