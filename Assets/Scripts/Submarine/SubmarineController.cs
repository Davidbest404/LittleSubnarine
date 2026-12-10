using UnityEngine;

public class SubmarineController : MonoBehaviour
{
    public static SubmarineController Instance { get; private set; }

    [Header("Текущее состояние")]
    [SerializeField] private float speedKnots;
    [SerializeField] private float headingDegrees;
    [SerializeField] private float depthMeters;

    [Header("Ограничения")]
    [SerializeField] private float maxSpeedKnots = 12f;
    [SerializeField] private float minDepth = 0f;
    [SerializeField] private float maxDepth = 200f;

    [Header("Скорости изменения")]
    [SerializeField] private float speedChangeRate = 2f;
    [SerializeField] private float turnRateDegPerSec = 3f;
    [SerializeField] private float diveRateMPerSec = 1.5f;

    [Header("Порог всплытия")]
    [SerializeField] private float surfaceThreshold = 0.5f;

    private float _targetSpeed;
    private float _targetHeading;
    private float _targetDepth;

    public float SpeedKnots => speedKnots;
    public float HeadingDegrees => headingDegrees;
    public float DepthMeters => depthMeters;
    public bool IsSurfaced => depthMeters <= surfaceThreshold;
    public float MaxSpeedKnots => maxSpeedKnots;
    public float MaxDepthMeters => maxDepth;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        _targetSpeed = speedKnots;
        _targetHeading = headingDegrees;
        _targetDepth = depthMeters;
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        speedKnots = Mathf.MoveTowards(speedKnots, _targetSpeed, speedChangeRate * dt);
        headingDegrees = Mathf.MoveTowardsAngle(headingDegrees, _targetHeading, turnRateDegPerSec * dt);
        depthMeters = Mathf.MoveTowards(depthMeters, _targetDepth, diveRateMPerSec * dt);

        transform.rotation = Quaternion.Euler(0f, headingDegrees, 0f);

        float speedMs = speedKnots * 0.514444f;

        Vector3 current = Vector3.zero;
        if (UnderwaterCurrentField.Instance != null)
            current = UnderwaterCurrentField.Instance.GetCurrentAt(transform.position, depthMeters);

        Vector3 next = transform.position + (transform.forward * speedMs + current) * dt;
        next.y = -depthMeters;
        transform.position = next;
    }

    public void SetTargetSpeed(float knots) => _targetSpeed = Mathf.Clamp(knots, 0f, maxSpeedKnots);
    public void SetTargetHeading(float degrees) => _targetHeading = Mathf.Repeat(degrees, 360f);
    public void SetTargetDepth(float meters) => _targetDepth = Mathf.Clamp(meters, minDepth, maxDepth);

    public void Surface() => _targetDepth = 0f;

    public void ApplyExternalOffset(Vector3 worldOffset) => transform.position += worldOffset;

    public void ForceTeleport(Vector3 newPosition) => transform.position = newPosition;

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawSphere(transform.position, 50f);
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * 200f);
    }
}