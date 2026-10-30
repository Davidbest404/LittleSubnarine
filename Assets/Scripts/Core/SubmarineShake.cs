using UnityEngine;

/// <summary>
/// Тряска подлодки. Вешается на дочерний ShakeRoot (localPosition = 0 под Submarine).
/// Сохраняет локальную точку покоя, трясётся вокруг неё.
/// Игрок и всё, что должно трястись, — дочерние ShakeRoot.
/// </summary>
public class SubmarineShake : MonoBehaviour
{
    public static SubmarineShake Instance { get; private set; }
    public static event System.Action<float> OnShakeApplied;

    [Header("Параметры тряски")]
    [SerializeField] private float maxPositionOffset = 0.35f;
    [SerializeField] private float maxRotationOffset = 1.5f;
    [SerializeField] private float decaySpeed = 3f;

    private float _intensity;
    private float _seed;
    private Vector3 _basePos;
    private Quaternion _baseRot;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        _basePos = transform.localPosition;
        _baseRot = transform.localRotation;
        _seed = Random.value * 100f;
    }

    public void Shake(float intensity01)
    {
        intensity01 = Mathf.Clamp01(intensity01);
        _intensity = Mathf.Max(_intensity, intensity01);
        OnShakeApplied?.Invoke(intensity01);
    }

    private void Update()
    {
        if (_intensity <= 0.001f)
        {
            transform.localPosition = Vector3.Lerp(transform.localPosition, _basePos, Time.deltaTime * 5f);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, _baseRot, Time.deltaTime * 5f);
            return;
        }

        float t = Time.time * 25f;
        float x = (Mathf.PerlinNoise(_seed, t) - 0.5f) * 2f * maxPositionOffset * _intensity;
        float y = (Mathf.PerlinNoise(_seed + 10f, t) - 0.5f) * 2f * maxPositionOffset * _intensity;
        float rz = (Mathf.PerlinNoise(_seed + 20f, t) - 0.5f) * 2f * maxRotationOffset * _intensity;

        transform.localPosition = _basePos + new Vector3(x, y, 0f);
        transform.localRotation = _baseRot * Quaternion.Euler(0f, 0f, rz);

        _intensity = Mathf.MoveTowards(_intensity, 0f, decaySpeed * Time.deltaTime);
    }
}