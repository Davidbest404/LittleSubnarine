using UnityEngine;

public enum ShipType { Civilian, Military, Pirate }

[System.Serializable]
public class ShipData
{
    public int Id;
    public ShipType Type;
    public float SpeedKnots;
    public float CourseDegrees;
    public Vector3 WorldPosition;
    public float Health = 100f;
    public bool IsSunk;
    public bool Departed;
    public bool ScoreProcessed;
    public Vector3 Destination => _destination;

    public ShipDocument Document;
    public bool FollowsRoute;

    private Vector3 _destination;

    public bool IsActive => !IsSunk && !Departed;

    public void SetDestination(Vector3 dest) => _destination = dest;

    public void Tick(float deltaTime)
    {
        if (!IsActive) return;

        if (!FollowsRoute && Random.value < 0.01f)
        {
            // ѕират Ч раз в ~1.5 сек мен€ет направление случайным образом
            Vector2 dir = Random.insideUnitCircle.normalized;
            _destination = WorldPosition + new Vector3(dir.x, 0f, dir.y) * 500f;
        }

        float speedMs = SpeedKnots * 0.514444f;
        Vector3 toDest = _destination - WorldPosition;
        toDest.y = 0f;

        if (toDest.magnitude < 10f)
        {
            if (FollowsRoute) { Departed = true; return; }
            return;
        }

        Vector3 dir2 = toDest.normalized;
        WorldPosition += dir2 * speedMs * deltaTime;

        CourseDegrees = Mathf.Atan2(dir2.x, dir2.z) * Mathf.Rad2Deg;
        if (CourseDegrees < 0f) CourseDegrees += 360f;
    }
}