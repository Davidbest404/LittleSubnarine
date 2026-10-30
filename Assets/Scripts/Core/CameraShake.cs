using UnityEngine;

/// <summary>
/// Покачивание камеры от первого лица.
/// Чем выше усталость — тем больше амплитуда и частота.
/// Вешается на CameraPivot (родитель камеры), не на саму камеру.
/// </summary>
public class CameraShake : MonoBehaviour
{
    [Header("Базовая тряска (усталость = 0)")]
    [SerializeField] private float baseAmplitude = 0.02f;
    [SerializeField] private float baseFrequency = 0.5f;

    [Header("Добавка от усталости (усталость = 1)")]
    [SerializeField] private float fatigueAmplitudeAdd = 0.15f;
    [SerializeField] private float fatigueFrequencyAdd = 2.5f;

    private Vector3 _originalLocalPos;
    private float _seed;

    private void Awake()
    {
        _originalLocalPos = transform.localPosition;
        _seed = Random.value * 100f;
    }

    private void Update()
    {
        float fatigue = PlayerStats.Instance != null
            ? PlayerStats.Instance.Fatigue01
            : 0f;

        float amp = baseAmplitude + fatigueAmplitudeAdd * fatigue;
        float freq = baseFrequency + fatigueFrequencyAdd * fatigue;

        float t = Time.unscaledTime * freq;
        float x = (Mathf.PerlinNoise(_seed, t) - 0.5f) * 2f * amp;
        float y = (Mathf.PerlinNoise(_seed + 10f, t) - 0.5f) * 2f * amp;

        transform.localPosition = _originalLocalPos + new Vector3(x, y, 0f);
    }
}