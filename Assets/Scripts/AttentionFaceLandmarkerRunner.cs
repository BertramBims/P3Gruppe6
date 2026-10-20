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

        return new AttentionReading
        {
            FacePresent = true,
            LookingDown = Mathf.Clamp01((noseDrop + 0.1f) / 0.25f),
            HeadTurn = Mathf.Clamp01(Mathf.Abs(noseOffset) / 0.15f),
            FaceSize = faceWidth,
            NoseY = nose.y
        };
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

