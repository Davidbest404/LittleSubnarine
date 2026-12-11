using UnityEngine;
using UnityEngine.UI;

public class TorpedoDataComputer : MonoBehaviour
{
    [Header("Кнобы ввода")]
    [SerializeField] private TorpedoKnob bearingKnob;
    [SerializeField] private TorpedoKnob rangeKnob;
    [SerializeField] private TorpedoKnob speedKnob;
    [SerializeField] private TorpedoKnob courseKnob;

    [Header("Выход")]
    [SerializeField] private GaugeNeedle gyroNeedle;
    [SerializeField] private Transform tubeMuzzle;

    [Header("Параметры")]
    [SerializeField] private float torpedoSpeedKnots = 40f;
    [SerializeField] private float updateInterval = 0.2f;

    [Header("Допуск (Casual)")]
    [SerializeField] private float tolBearingDeg = 15f;
    [SerializeField] private float tolRangeMeters = 500f;
    [SerializeField] private float tolSpeedKnots = 4f;
    [SerializeField] private float tolCourseDeg = 25f;

    [Header("Индикатор")]
    [SerializeField] private Graphic solutionLight;

    [Header("Торпеда")]
    [SerializeField] private Torpedo torpedoPrefab;

    public float GyroAngle { get; private set; }
    public float TimeToImpact { get; private set; }
    public bool HasSolution { get; private set; }
    public bool IsSolutionValid { get; private set; }

    private float _timer;

    private void Update()
    {
        _timer -= Time.deltaTime;
        if (_timer <= 0f)
        {
            _timer = updateInterval;
            Recalculate();
        }

        if (gyroNeedle != null) gyroNeedle.SetValue(GyroAngle);
    }

    private void Recalculate()
    {
        HasSolution = false;
        IsSolutionValid = false;

        if (bearingKnob == null || rangeKnob == null ||
            speedKnob == null || courseKnob == null) return;

        var sub = SubmarineController.Instance;
        if (sub == null) return;

        float relBearing = bearingKnob.Value;
        float range = rangeKnob.Value;
        float tgtSpeed = speedKnob.Value;
        float tgtCourse = courseKnob.Value;

        float worldBearing = sub.HeadingDegrees + relBearing;
        Vector3 targetPos = sub.transform.position + new Vector3(
            Mathf.Sin(worldBearing * Mathf.Deg2Rad) * range, 0f,
            Mathf.Cos(worldBearing * Mathf.Deg2Rad) * range);

        if (TryComputeSolution(sub.transform.position, sub.HeadingDegrees,
                               targetPos, tgtCourse, tgtSpeed, torpedoSpeedKnots,
                               out float gyro, out float tti))
        {
            GyroAngle = gyro;
            TimeToImpact = tti;
            HasSolution = true;
        }

        if (GameDifficulty.Mode == DifficultyMode.Casual && ConvoySpawner.Instance != null)
        {
            foreach (var ship in ConvoySpawner.Instance.AllShips)
            {
                if (!ship.IsActive || ship.Type == ShipType.Civilian) continue;

                Vector3 d = ship.WorldPosition - sub.transform.position;
                d.y = 0f;
                float actualRange = d.magnitude;
                float actualBearing = Mathf.DeltaAngle(sub.HeadingDegrees,
                    Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);

                bool ok =
                    Mathf.Abs(Mathf.DeltaAngle(relBearing, actualBearing)) <= tolBearingDeg &&
                    Mathf.Abs(range - actualRange) <= tolRangeMeters &&
                    Mathf.Abs(tgtSpeed - ship.SpeedKnots) <= tolSpeedKnots &&
                    Mathf.Abs(Mathf.DeltaAngle(tgtCourse, ship.CourseDegrees)) <= tolCourseDeg;

                if (ok) { IsSolutionValid = true; break; }
            }
        }

        UpdateSolutionLight();
    }

    private void UpdateSolutionLight()
    {
        if (solutionLight == null) return;
        solutionLight.color = IsSolutionValid
            ? new Color(0.2f, 1f, 0.2f, 0.9f)
            : new Color(0.4f, 0.1f, 0.1f, 0.6f);
    }

    public static bool TryComputeSolution(
        Vector3 subPos, float subHeadingDeg,
        Vector3 targetPos, float targetCourseDeg, float targetSpeedKnots,
        float torpedoSpeedKnots,
        out float gyroAngleDeg, out float timeToImpact)
    {
        float Vt = targetSpeedKnots * 0.514444f;
        float Vtorp = torpedoSpeedKnots * 0.514444f;

        Vector3 P = targetPos - subPos; P.y = 0f;
        float D = P.magnitude;
        if (D < 10f) { gyroAngleDeg = 0; timeToImpact = 0; return false; }

        float cr = targetCourseDeg * Mathf.Deg2Rad;
        Vector3 V_T = new Vector3(Mathf.Sin(cr), 0f, Mathf.Cos(cr)) * Vt;

        float dot = Vector3.Dot(P, V_T);
        float a = Vtorp * Vtorp - Vt * Vt;
        if (a < 0.001f) { gyroAngleDeg = 0; timeToImpact = 0; return false; }

        float disc = dot * dot + a * D * D;
        if (disc < 0f) { gyroAngleDeg = 0; timeToImpact = 0; return false; }

        float t = (dot + Mathf.Sqrt(disc)) / a;
        if (t < 0f) { gyroAngleDeg = 0; timeToImpact = 0; return false; }

        Vector3 intercept = P + V_T * t;
        float worldBearing = Mathf.Atan2(intercept.x, intercept.z) * Mathf.Rad2Deg;

        gyroAngleDeg = Mathf.DeltaAngle(subHeadingDeg, worldBearing);
        timeToImpact = t;
        return true;
    }

    public void Fire()
    {
        Debug.Log("[TDC] Fire() вызван");

        if (torpedoPrefab == null)
        {
            Debug.LogError("[TDC] torpedoPrefab = null! Не назначен в инспекторе.");
            return;
        }
        if (tubeMuzzle == null)
        {
            Debug.LogError("[TDC] tubeMuzzle = null! Не назначен в инспекторе.");
            return;
        }
        if (!HasSolution)
        {
            Debug.LogError($"[TDC] HasSolution = false! Проверь кнобы:\n" +
                $"  Bearing: {(bearingKnob != null ? bearingKnob.Value.ToString("F0") : "NULL")}\n" +
                $"  Range:   {(rangeKnob != null ? rangeKnob.Value.ToString("F0") : "NULL")}\n" +
                $"  Speed:   {(speedKnob != null ? speedKnob.Value.ToString("F1") : "NULL")}\n" +
                $"  Course:  {(courseKnob != null ? courseKnob.Value.ToString("F0") : "NULL")}\n" +
                $"  Дистанция должна быть > 10 м, иначе решения нет.");
            return;
        }
        if (TorpedoStorage.Instance != null && !TorpedoStorage.Instance.TryConsume())
        {
            Debug.LogError("[TDC] TorpedoStorage пуст — торпед не осталось!");
            return;
        }

        float hdg = SubmarineController.Instance.HeadingDegrees;
        Vector3 launchDir = new Vector3(
            Mathf.Sin(hdg * Mathf.Deg2Rad), 0f, Mathf.Cos(hdg * Mathf.Deg2Rad));

        var torp = Instantiate(torpedoPrefab, tubeMuzzle.position, Quaternion.LookRotation(launchDir));
        torp.Launch(launchDir, GyroAngle);

        Debug.Log($"[TDC] Залп! Гиро {GyroAngle:F1}°, TTI ~{TimeToImpact:F0} сек, " +
                  $"позиция {tubeMuzzle.position}");
    }
}