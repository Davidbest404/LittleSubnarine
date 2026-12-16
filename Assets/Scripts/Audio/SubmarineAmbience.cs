using UnityEngine;

/// <summary>
/// Фоновый гул подлодки. На поверхности громче, на глубине тише и глуше.
/// </summary>
public class SubmarineAmbience : MonoBehaviour
{
    [Header("Звук")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip ambientClip;

    [Header("Параметры громкости")]
    [SerializeField] private float surfaceVolume = 0.5f;
    [SerializeField] private float depthVolume = 0.25f;
    [SerializeField] private float maxDepthForFade = 200f;
    [SerializeField] private float fadeSpeed = 2f;

    private void Awake()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.clip = ambientClip;
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // 2D
        audioSource.volume = 0f;
    }

    private void Start()
    {
        if (ambientClip != null) audioSource.Play();
    }

    private void Update()
    {
        var sub = SubmarineController.Instance;
        if (sub == null) return;

        float depth01 = Mathf.Clamp01(sub.DepthMeters / maxDepthForFade);
        float targetVolume = Mathf.Lerp(surfaceVolume, depthVolume, depth01);

        audioSource.volume = Mathf.MoveTowards(
            audioSource.volume, targetVolume, fadeSpeed * Time.unscaledDeltaTime);
    }
}