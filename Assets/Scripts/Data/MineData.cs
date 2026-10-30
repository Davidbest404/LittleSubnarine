using UnityEngine;

/// <summary>
/// Данные морской мины. Не MonoBehaviour.
/// Проверяется на пересечение радиуса с позицией подлодки.
/// </summary>
[System.Serializable]
public class MineData
{
    public Vector3 Position;
    public float TriggerRadius = 25f;
    public float HullDamage = 40f;
    public float SystemDamage = 20f;
    public float ShakeIntensity = 1f;
    public bool Triggered;
}