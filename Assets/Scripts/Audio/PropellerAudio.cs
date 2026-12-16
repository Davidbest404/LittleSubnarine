using UnityEngine;

/// <summary>
/// Звук винтов. Чем быстрее ход — тем громче и выше тон.
/// На глубине звук глуше (низкий pitch).
/// </summary>
public class PropellerAudio : MonoBehaviour
{
    [Header("Звук")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip propellerClip;

    [Header("Громкость от скорости")]
    [SerializeField] private float minVolume = 0.05f;
    [SerializeField] private float maxVolume = 0.7f;

    [Header("Pitch от скорости")]
    [SerializeField] private float minPitch = 0.7f;
    [SerializeField] private float maxPitch = 1.3f;

    [Header("Глубина (приглушение)")]
    [Tooltip("На глубине pitch падает до этого значения")]
    [SerializeField] private float depthPitchFactor = 0.85f;
    [SerializeField] private float maxDepthForFade = 200f;

    [Header("Сглаживание")]
    [SerializeField] private float smoothSpeed = 4f;

    private float _currentVolume;
    private float _currentPitch = 1f;

    private void Awake()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.clip = propellerClip;
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 0f;
    }

    private void Start()
    {
        if (propellerClip != null) audioSource.Play();
    }

    private void Update()
    {
        var sub = SubmarineController.Instance;
        if (sub == null) return;

        float speed01 = Mathf.Clamp01(sub.SpeedKnots / sub.MaxSpeedKnots);
        float depth01 = Mathf.Clamp01(sub.DepthMeters / maxDepthForFade);

        float targetVolume = Mathf.Lerp(minVolume, maxVolume, speed01);
        float targetPitch = Mathf.Lerp(minPitch, maxPitch, speed01);
        targetPitch *= Mathf.Lerp(1f, depthPitchFactor, depth01);

        _currentVolume = Mathf.MoveTowards(
            _currentVolume, targetVolume, smoothSpeed * Time.unscaledDeltaTime);
        _currentPitch = Mathf.MoveTowards(
            _currentPitch, targetPitch, smoothSpeed * Time.unscaledDeltaTime);

        audioSource.volume = _currentVolume;
        audioSource.pitch = _currentPitch;
    }
}