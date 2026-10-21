using UnityEngine;

public class MouseCameraDrift : MonoBehaviour
{
    [SerializeField] private float _maxAngle = 12f;
    [SerializeField] private float _lerpSpeed = 5f;   // higher = faster follow

    private Quaternion _startRot;

    private void Start()
    {
        _startRot = transform.rotation;
    }

    private void Update()
    {
        Vector2 mouse = new Vector2(
            Input.mousePosition.x / Screen.width - 0.5f,
            Input.mousePosition.y / Screen.height - 0.5f);

        mouse = Vector2.ClampMagnitude(mouse, 1f);

        float deadZone = 0.15f;
        float mag = mouse.magnitude;
        if (mag < deadZone) mouse = Vector2.zero;
        else mouse = mouse.normalized * ((mag - deadZone) / (1f - deadZone));

        Quaternion targetRot = _startRot * Quaternion.Euler(-mouse.y * _maxAngle, mouse.x * _maxAngle, 0f);

        // Exponential smoothing — no velocity state, no overshoot, no jitter
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-_lerpSpeed * Time.deltaTime));
    }
}
