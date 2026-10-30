using UnityEngine;

/// <summary>
/// Стрелка аналогового прибора. Вращается по значению 0..1.
/// Вешается на объект-стрелку (дочерний к корпусу прибора).
/// </summary>
public class GaugeNeedle : MonoBehaviour
{
    [SerializeField] private float minAngle = 135f;
    [SerializeField] private float maxAngle = -135f;

    public void SetNormalizedValue(float t)
    {
        t = Mathf.Clamp01(t);
        float angle = Mathf.Lerp(minAngle, maxAngle, t);
        transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}