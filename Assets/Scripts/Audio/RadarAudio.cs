using UnityEngine;

/// <summary>
/// Звуки радара: пик при проходе развёртки через контакт,
/// тихий гул мотора (loop).
/// </summary>
public class RadarAudio : MonoBehaviour
{
    [Header("Пик контакта")]
    [SerializeField] private AudioSource pingSource;
    [SerializeField] private AudioClip shipPingClip;
    [SerializeField] private AudioClip minePingClip;
    [SerializeField] private float shipPingVolume = 0.6f;
    [SerializeField] private float minePingVolume = 0.4f;
    [SerializeField] private float pingCooldown = 0.05f;

    [Header("Гул развёртки")]
    [SerializeField] private AudioSource sweepSource;
    [SerializeField] private AudioClip sweepClip;
    [SerializeField] private float sweepVolume = 0.15f;

    private float _lastPingTime;

    private void OnEnable()
    {
        RadarSystem.OnContactSwept += HandleContactSwept;
    }

    private void OnDisable()
    {
        RadarSystem.OnContactSwept -= HandleContactSwept;
    }

    private void Start()
    {
        if (sweepSource != null && sweepClip != null)
        {
            sweepSource.clip = sweepClip;
            sweepSource.loop = true;
            sweepSource.spatialBlend = 0f;
            sweepSource.volume = sweepVolume;
            sweepSource.Play();
        }
    }

    private void HandleContactSwept(int id, bool isMine)
    {
        if (pingSource == null) return;
        if (Time.unscaledTime - _lastPingTime < pingCooldown) return;

        AudioClip clip = isMine ? minePingClip : shipPingClip;
        if (clip == null) return;

        _lastPingTime = Time.unscaledTime;
        pingSource.pitch = isMine ? 0.8f : 1f;
        pingSource.PlayOneShot(clip, isMine ? minePingVolume : shipPingVolume);
    }
}