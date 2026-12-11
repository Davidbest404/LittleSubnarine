using UnityEngine;
using TMPro;

/// <summary>
/// Физический отчёт о состоянии подлодки на стене.
/// Открывается по E, обновляется каждые 0.5 сек пока открыт.
/// </summary>
public class StatusPaper : MonoBehaviour, IInteractable
{
    [Header("UI")]
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private GameObject highlightFrame;
    [SerializeField] private float refreshInterval = 0.5f;

    private bool _open;
    private float _timer;

    public string GetInteractionText() =>
        _open ? "Отпустите E, чтобы закрыть" : "Проверить состояние";

    public void OnHoverEnter() { if (highlightFrame != null) highlightFrame.SetActive(true); }
    public void OnHoverExit() { if (highlightFrame != null) highlightFrame.SetActive(false); }

    public void OnInteractStart(GameObject interactor)
    {
        _open = true;
        CursorManager.Instance?.SetCaptured(true);

        var pc = interactor.GetComponent<PlayerController>() ?? FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.CanMove = false;

        _timer = 0f;
        Refresh();
    }

    public void OnInteractHold(GameObject interactor, float dt)
    {
        if (!_open) return;
        _timer -= dt;
        if (_timer <= 0f) { _timer = refreshInterval; Refresh(); }
    }

    public void OnInteractEnd(GameObject interactor)
    {
        _open = false;
        if (statusText != null) statusText.text = "— отчёт закрыт —";
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.CanMove = true;
    }

    private void Refresh()
    {
        if (statusText == null) return;

        var hp = PlayerHealth.Instance;
        var res = FindFirstObjectByType<SubmarineResources>();
        var ps = PlayerStats.Instance;
        var sc = ScoreManager.Instance;
        var sub = SubmarineController.Instance;

        float hull = hp != null ? hp.Hull : 0f;
        float systems = hp != null ? hp.Systems : 0f;
        float speed = sub != null ? sub.SpeedKnots : 0f;
        float heading = sub != null ? sub.HeadingDegrees : 0f;
        float depth = sub != null ? sub.DepthMeters : 0f;
        float diesel = res != null ? res.Diesel : 0f;
        float battery = res != null ? res.Battery : 0f;
        float oxygen = res != null ? res.Oxygen : 0f;
        float hunger = ps != null ? ps.Hunger : 0f;
        float fatigue = ps != null ? ps.Fatigue01 * 100f : 0f;

        int score = sc != null ? sc.Score : 0;
        int rep = sc != null ? sc.Reputation : 0;
        int mSunk = sc != null ? sc.MilitarySunk : 0;
        int pSunk = sc != null ? sc.PirateSunk : 0;
        int cSunk = sc != null ? sc.CivilianSunk : 0;
        int mSkip = sc != null ? sc.MilitarySkipped : 0;

        statusText.text =
$@"СОСТОЯНИЕ ПОДЛОДКИ
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
КОРПУС
  Корпус:      {hull,5:F0} / 100
  Системы:     {systems,5:F0} / 100

ХОД
  Скорость:    {speed,5:F1} / 12 уз
  Курс:        {heading,5:F0}°
  Глубина:     {depth,5:F0} м

ЗАПАСЫ
  Дизель:      {diesel,5:F0} %
  Батарея:     {battery,5:F0} %
  Кислород:    {oxygen,5:F0} %

ЭКИПАЖ
  Голод:       {hunger,5:F0} / 100
  Усталость:   {fatigue,5:F0} / 100

СЧЁТ
  Очки:        {score,5}
  Репутация:   {rep,5}

  Потоплено:   воен. {mSunk}, пир. {pSunk}, гражд. {cSunk}
  Пропущено:   воен. {mSkip}
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━";
    }
}