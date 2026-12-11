using UnityEngine;

public class Torpedo : MonoBehaviour
{
    [SerializeField] private float speedKnots = 40f;
    [SerializeField] private float maxLifeSeconds = 90f;
    [SerializeField] private float hitRadiusCasual = 60f;
    [SerializeField] private float hitRadiusExpert = 20f;
    [SerializeField] private float damage = 120f;

    [Header("Ãèðîñêîï")]
    [SerializeField] private float armDistanceMeters = 12f;
    [SerializeField] private float gyroTurnRateDegPerSec = 8f;

    [Header("VFX")]
    [SerializeField] private GameObject explosionPrefab;

    private Vector3 _launchDirection;
    private float _gyroAngle;
    private Vector3 _finalDirection;
    private float _speedMs;
    private float _life;
    private float _distanceTraveled;
    private bool _fired;

    public static readonly System.Collections.Generic.List<Torpedo> Active = new();

    private void OnEnable() => Active.Add(this);
    private void OnDisable() => Active.Remove(this);

    public void Launch(Vector3 launchDirection, float gyroAngleDeg)
    {
        _launchDirection = launchDirection.normalized;
        _gyroAngle = gyroAngleDeg;
        _finalDirection = Quaternion.Euler(0f, gyroAngleDeg, 0f) * _launchDirection;
        _speedMs = speedKnots * 0.514444f;
        _life = 0f;
        _distanceTraveled = 0f;
        _fired = true;
    }

    private void Update()
    {
        if (!_fired) return;

        _life += Time.deltaTime;
        if (_life > maxLifeSeconds) { Destroy(gameObject); return; }

        if (_distanceTraveled < armDistanceMeters)
        {
            transform.position += _launchDirection * _speedMs * Time.deltaTime;
            _distanceTraveled += _speedMs * Time.deltaTime;
        }
        else
        {
            float currentGyro = Vector3.SignedAngle(_launchDirection, transform.forward, Vector3.up);

            if (Mathf.Abs(Mathf.DeltaAngle(currentGyro, _gyroAngle)) > 0.5f)
            {
                float step = gyroTurnRateDegPerSec * Time.deltaTime;
                float newGyro = Mathf.MoveTowardsAngle(currentGyro, _gyroAngle, step);
                Vector3 newDir = Quaternion.Euler(0f, newGyro, 0f) * _launchDirection;
                transform.rotation = Quaternion.LookRotation(newDir);
                transform.position += newDir * _speedMs * Time.deltaTime;
            }
            else
            {
                transform.rotation = Quaternion.LookRotation(_finalDirection);
                transform.position += _finalDirection * _speedMs * Time.deltaTime;
            }
        }

        CheckHit();
    }

    private void CheckHit()
    {
        if (ConvoySpawner.Instance == null) return;

        float hitR = GameDifficulty.Mode == DifficultyMode.Casual ? hitRadiusCasual : hitRadiusExpert;

        foreach (var ship in ConvoySpawner.Instance.AllShips)
        {
            if (!ship.IsActive || ship.IsSunk) continue;

            if (Vector3.Distance(ship.WorldPosition, transform.position) < hitR)
            {
                ship.Health -= damage;
                if (ship.Health <= 0f) ship.IsSunk = true;

                if (explosionPrefab != null)
                    Instantiate(explosionPrefab, transform.position, Quaternion.identity);

                Debug.Log($"[Torpedo] ÏÎÏÀÄÀÍÈÅ â #{ship.Id}! HP: {ship.Health:F0}");
                Destroy(gameObject);
                return;
            }
        }
    }
}