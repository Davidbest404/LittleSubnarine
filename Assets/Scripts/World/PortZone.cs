using UnityEngine;

/// <summary>
/// Триггер-зона порта. Реагирует на всплытие + нахождение внутри радиуса.
/// Запускает обслуживание. Визуала нет — только Gizmos для теста.
/// </summary>
public class PortZone : MonoBehaviour
{
    [SerializeField] private float radiusMeters = 400f;
    [SerializeField] private float checkInterval = 1f;

    private float _nextCheck;

    public void Initialize(float radius) => radiusMeters = radius;

    private void Update()
    {
        if (Time.time < _nextCheck) return;
        _nextCheck = Time.time + checkInterval;

        if (PortServiceManager.Instance == null) return;
        if (PortServiceManager.Instance.IsActive) return;

        var sub = SubmarineController.Instance;
        if (sub == null || !sub.IsSurfaced) return;

        float dist = Vector3.Distance(
            new Vector3(sub.transform.position.x, 0f, sub.transform.position.z),
            new Vector3(transform.position.x, 0f, transform.position.z));

        if (dist <= radiusMeters)
            PortServiceManager.Instance.StartService();
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 1f, 0.2f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, radiusMeters);
    }
}