using Mediapipe.Tasks.Vision.FaceDetector;
using UnityEngine;

public class ProcrastinationMonitor : MonoBehaviour
{
    [SerializeField] private AttentionFaceLandmarkerRunner _faceDetector;
    [SerializeField] private Diagnostics _systemDiagnostics;

    // The single score your game reads
    public float DistractionScore {  get; private set; }

    [Header("Weights - tune these")]
    [SerializeField] private float _cvWeight = 0.5f;
    [SerializeField] private float _sysWeight = 0.5f;

    private void Update()
    {
        float cvScore = 1f;
        if(_faceDetector != null && _faceDetector.Reading.FacePresent)
        {
            // Face signals: looking down is the big one, head turn adds a bit
            cvScore = Mathf.Max(_faceDetector.Reading.LookingDown,
                _faceDetector.Reading.HeadTurn * 0.5f);
        }

        float sysScore = _systemDiagnostics != null
            ? _systemDiagnostics.currentDistractionScore
            : 0f;

        if (_faceDetector == null)
            cvScore = sysScore;

        //sysScore = 1 - sysScore;

        DistractionScore = Mathf.Clamp01(cvScore * _cvWeight + sysScore * _sysWeight);
        Debug.Log($"Distraction score: {DistractionScore}, diagnostics: {sysScore}, face: {cvScore}");
    }
}
