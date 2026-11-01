using UnityEngine;

/// <summary>
/// Универсальная стрелка прибора.
/// Интерполирует И позицию, И поворот между двумя маркерами A и B.
/// 
/// По умолчанию использует "сырую" интерполяцию знаковых эйлеровых углов,
/// поэтому поддерживает дуги больше 180°. Пример: A с поворотом Z=125,
/// B с поворотом Z=-125 — стрелка пройдёт 250° через 0, а не 110° через 180.
/// 
/// Если включить Shortest Path — используется Quaternion.Slerp (кратчайший путь,
/// как у обычного компаса). Для калиброванных приборов это обычно НЕ нужно.
/// 
/// A и B — пустые GameObject'ы в иерархии.
/// </summary>
public class GaugeNeedle : MonoBehaviour
{
    [Header("Маркеры крайних положений")]
    [Tooltip("Положение стрелки при minValue. Пусто — берётся стартовое состояние стрелки.")]
    [SerializeField] private Transform anchorA;

    [Tooltip("Положение стрелки при maxValue. Пусто — берётся состояние стрелки при старте.")]
    [SerializeField] private Transform anchorB;

    [Header("Диапазон значений")]
    [SerializeField] private float minValue = 0f;
    [SerializeField] private float maxValue = 100f;

    [Header("Сглаживание")]
    [Tooltip("Скорость движения стрелки (единиц t/сек). 0 — мгновенно.")]
    [SerializeField] private float smoothSpeed = 5f;

    [Header("Поворот")]
    [Tooltip("Если включено — кратчайший путь (Quaternion.Slerp). " +
             "Если выключено (по умолчанию) — сырая интерполяция эйлеровых углов, " +
             "поддерживает дуги >180° (например, через 0).")]
    [SerializeField] private bool shortestPath = false;

    private Vector3 _localPosA;
    private Vector3 _localPosB;
    private Quaternion _localRotA;
    private Quaternion _localRotB;
    private Vector3 _signedEulerA;
    private Vector3 _signedEulerB;

    private float _targetT;
    private float _currentT;

    private void Awake()
    {
        Transform parent = transform.parent;

        // --- Позиции A и B в локальном пространстве родителя ---
        if (anchorA != null)
        {
            _localPosA = parent != null
                ? parent.InverseTransformPoint(anchorA.position)
                : anchorA.localPosition;
            _localRotA = parent != null
                ? Quaternion.Inverse(parent.rotation) * anchorA.rotation
                : anchorA.localRotation;
        }
        else
        {
            _localPosA = transform.localPosition;
            _localRotA = transform.localRotation;
        }

        if (anchorB != null)
        {
            _localPosB = parent != null
                ? parent.InverseTransformPoint(anchorB.position)
                : anchorB.localPosition;
            _localRotB = parent != null
                ? Quaternion.Inverse(parent.rotation) * anchorB.rotation
                : anchorB.localRotation;
        }
        else
        {
            _localPosB = _localPosA;
            _localRotB = _localRotA;
        }

        // --- Предрасчёт знаковых эйлеров для сырой интерполяции ---
        _signedEulerA = ToSignedEuler(_localRotA);
        _signedEulerB = ToSignedEuler(_localRotB);

        // Стартовое положение — A
        _currentT = 0f;
        Apply();
    }

    /// <summary>Установить значение. Стрелка плавно поедет к соответствующему T.</summary>
    public void SetValue(float value)
    {
        _targetT = Mathf.InverseLerp(minValue, maxValue, Mathf.Clamp(value, minValue, maxValue));

        if (smoothSpeed <= 0f)
        {
            _currentT = _targetT;
            Apply();
        }
    }

    private void Update()
    {
        if (smoothSpeed <= 0f) return;
        if (Mathf.Approximately(_currentT, _targetT)) return;

        _currentT = Mathf.MoveTowards(_currentT, _targetT, smoothSpeed * Time.deltaTime);
        Apply();
    }

    private void Apply()
    {
        // Позиция — простая линейная интерполяция
        transform.localPosition = Vector3.Lerp(_localPosA, _localPosB, _currentT);

        if (shortestPath)
        {
            // Кратчайший путь (обычный Slerp) — для компасов и т.п.
            transform.localRotation = Quaternion.Slerp(_localRotA, _localRotB, _currentT);
        }
        else
        {
            // Сырая интерполяция знаковых эйлеров.
            // -125° -> 125° пройдёт через 0 (250° дуга), а не через 180 (110° дуга).
            Vector3 eulerLerp = new Vector3(
                Mathf.Lerp(_signedEulerA.x, _signedEulerB.x, _currentT),
                Mathf.Lerp(_signedEulerA.y, _signedEulerB.y, _currentT),
                Mathf.Lerp(_signedEulerA.z, _signedEulerB.z, _currentT));

            transform.localRotation = Quaternion.Euler(eulerLerp);
        }
    }

    /// <summary>
    /// Преобразует эйлеровы углы из диапазона [0, 360) в знаковые [-180, 180].
    /// Это критично: Unity's eulerAngles возвращает -125 как 235, а нам нужно -125,
    /// чтобы Mathf.Lerp дал 0 на середине между 125 и -125.
    /// </summary>
    private static Vector3 ToSignedEuler(Quaternion q)
    {
        Vector3 e = q.eulerAngles;
        if (e.x > 180f) e.x -= 360f;
        if (e.y > 180f) e.y -= 360f;
        if (e.z > 180f) e.z -= 360f;
        return e;
    }
}