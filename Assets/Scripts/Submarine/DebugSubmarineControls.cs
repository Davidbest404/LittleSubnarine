using UnityEngine;

/// <summary>
/// ¬–≈ћ≈ЌЌџ≈ клавиши дл€ управлени€ подлодкой в этапе 3.
/// ¬ этапе 5 удалить Ч управление будет через физические рычаги.
/// I/K Ч скорость, J/L Ч курс, U/O Ч глубина, Y Ч всплыть, H Ч перископна€, T Ч телепорт вперЄд.
/// </summary>
[RequireComponent(typeof(SubmarineController))]
public class DebugSubmarineControls : MonoBehaviour
{
    [SerializeField] private float headingStep = 5f;
    [SerializeField] private float depthStep = 10f;
    [SerializeField] private float teleportDistance = 500f;

    private SubmarineController _sub;

    private void Awake()
    {
        _sub = GetComponent<SubmarineController>();
    }

    private void Update()
    {
        if (_sub == null) return;

        if (Input.GetKeyDown(KeyCode.I))
            _sub.SetTargetSpeed(Mathf.Min(_sub.MaxSpeedKnots, _sub.SpeedKnots + 1f));
        if (Input.GetKeyDown(KeyCode.K))
            _sub.SetTargetSpeed(Mathf.Max(0f, _sub.SpeedKnots - 1f));

        if (Input.GetKeyDown(KeyCode.J))
            _sub.SetTargetHeading(_sub.HeadingDegrees - headingStep);
        if (Input.GetKeyDown(KeyCode.L))
            _sub.SetTargetHeading(_sub.HeadingDegrees + headingStep);

        if (Input.GetKeyDown(KeyCode.U))
            _sub.SetTargetDepth(_sub.DepthMeters - depthStep);
        if (Input.GetKeyDown(KeyCode.O))
            _sub.SetTargetDepth(_sub.DepthMeters + depthStep);

        if (Input.GetKeyDown(KeyCode.Y))
            _sub.Surface();
        if (Input.GetKeyDown(KeyCode.H))
            _sub.DiveToPeriscope();

        if (Input.GetKeyDown(KeyCode.T))
            _sub.ForceTeleport(_sub.transform.position + _sub.transform.forward * teleportDistance);
    }
}