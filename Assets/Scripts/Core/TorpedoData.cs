using UnityEngine;

/// <summary>
/// Данные одной торпеды. Не MonoBehaviour.
/// Обновляется TorpedoManager каждый кадр.
/// </summary>
public class TorpedoData
{
    public int Id;
    public Vector3 Position;
    public Vector3 LaunchDirection;      // курс лодки на момент выстрела
    public Vector3 FinalDirection;       // направление после поворота на гироугол
    public Vector3 CurrentDirection;     // текущее направление
    public Vector3 TargetPoint;          // точка перехвата (для Gizmos)
    public int TargetShipId = -1;        // -1 если цель не определена

    public float GyroAngle;
    public float SpeedMs;
    public float ArmDistance;
    public float GyroTurnRateDegPerSec;
    public float Traveled;
    public float Life;
    public float MaxLife;
    public float Damage;
    public float HitRadius;

    public bool IsActive = true;
    public bool GyroReached;             // уже повернул на гироугол
}