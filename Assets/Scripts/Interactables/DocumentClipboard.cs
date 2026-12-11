using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class DocumentClipboard : MonoBehaviour, IInteractable
{
    [Header("UI")]
    [SerializeField] private TextMeshProUGUI documentText;
    [SerializeField] private GameObject highlightFrame; // подсветка при наведении

    [Header("Настройки")]
    [SerializeField] private Color normalColor = new Color(0.15f, 0.12f, 0.08f);

    private bool _open;
    private int _index;
    private readonly List<ShipData> _browsable = new();

    public string GetInteractionText() =>
        _open ? "A/D — листать, отпустите E чтобы закрыть" : "Открыть документы";

    public void OnHoverEnter() { if (highlightFrame != null) highlightFrame.SetActive(true); }
    public void OnHoverExit() { if (highlightFrame != null) highlightFrame.SetActive(false); }

    public void OnInteractStart(GameObject interactor)
    {
        _open = true;
        CursorManager.Instance?.SetCaptured(true);

        var pc = interactor.GetComponent<PlayerController>() ?? FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.CanMove = false;

        _browsable.Clear();
        if (ConvoySpawner.Instance != null)
            foreach (var s in ConvoySpawner.Instance.AllShips)
                if (s.IsActive && s.Document != null) _browsable.Add(s);

        _index = 0;
        Refresh();
    }

    public void OnInteractHold(GameObject interactor, float dt)
    {
        if (!_open || _browsable.Count == 0) return;

        if (Input.GetKeyDown(KeyCode.A))
        {
            _index = (_index - 1 + _browsable.Count) % _browsable.Count;
            Refresh();
        }
        if (Input.GetKeyDown(KeyCode.D))
        {
            _index = (_index + 1) % _browsable.Count;
            Refresh();
        }
    }

    public void OnInteractEnd(GameObject interactor)
    {
        _open = false;
        if (documentText != null) documentText.text = "— документы закрыты —";
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.CanMove = true;
    }

    private void Refresh()
    {
        if (documentText == null) return;

        if (_browsable.Count == 0)
        {
            documentText.text = "— нет активных контактов —";
            return;
        }

        var s = _browsable[_index];
        var d = s.Document;

        string body =
$@"СУДОВЫЕ ДОКУМЕНТЫ       [{_index + 1}/{_browsable.Count}]
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
ID корабля:        {d.ShipId}
Название:          {d.ShipName}

Флаг:              {d.Flag}
Порт приписки:     {d.PortOfOrigin}
Пункт назначения:  {d.Destination}

Заявленный курс:   {d.DeclaredCourseDegrees:F0}°
Заявл. скорость:   {d.DeclaredSpeedKnots:F1} уз

Груз:              {d.Cargo}

Дата выдачи:       {d.IssueDay:D2}.{d.IssueMonth:D2}.{d.IssueYear}
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Сверьте данные с радаром и картой";

        documentText.text = body;
        documentText.color = normalColor;
    }
}