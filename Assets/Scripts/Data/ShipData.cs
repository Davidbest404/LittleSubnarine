using UnityEngine;

public enum ShipType
{
    Civilian,
    Military,
    Pirate
}

/// <summary>
/// Данные корабля. Не MonoBehaviour — просто класс в списке у ConvoySpawner.
/// Двигается по прямой к точке назначения.
/// </summary>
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

    /// <summary>Активен, пока не потоплен и не ушёл с карты.</summary>
    public bool IsActive => !IsSunk && !Departed;

    private Vector3 _destination;

    public void SetDestination(Vector3 dest) => _destination = dest;

    public void Tick(float deltaTime)
    {
        if (!IsActive) return;

        float speedMs = SpeedKnots * 0.514444f; // узел -> м/с
        Vector3 toDest = _destination - WorldPosition;
        toDest.y = 0f;

        if (toDest.magnitude < 10f)
        {
            Departed = true;
            return;
        }

        Vector3 dir = toDest.normalized;
        WorldPosition += dir * speedMs * deltaTime;

        CourseDegrees = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        if (CourseDegrees < 0f) CourseDegrees += 360f;
    }
}