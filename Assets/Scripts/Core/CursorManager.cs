using UnityEngine;

/// <summary>
/// Управляет захватом курсора.
/// Старт — захвачен и скрыт.
/// ESC — отпустить (только отпускает, не переключает).
/// Клик ЛКМ при отпущенном курсоре — захватить обратно.
/// Терминалы могут принудительно управлять через SetCaptured().
/// </summary>
public class CursorManager : MonoBehaviour
{
    public static CursorManager Instance { get; private set; }

    [Header("Настройки")]
    [SerializeField] private bool captureOnStart = true;
    [SerializeField] private bool releaseOnEscape = true;
    [SerializeField] private bool recaptureOnClick = true;

    private bool _isCaptured;

    /// <summary>Состояние: true — курсор захвачен игрой.</summary>
    public bool IsCaptured => _isCaptured;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        if (captureOnStart) Capture();
        else Release();
    }

    private void Update()
    {
        if (releaseOnEscape && Input.GetKeyDown(KeyCode.Escape))
        {
            if (_isCaptured) Release();
            return;
        }

        if (recaptureOnClick && !_isCaptured && Input.GetMouseButtonDown(0))
        {
            // Если клик попал на UI — не захватываем
            if (UnityEngine.EventSystems.EventSystem.current != null &&
                UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                return;
            Capture();
        }
    }

    public void Capture()
    {
        _isCaptured = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void Release()
    {
        _isCaptured = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void SetCaptured(bool captured)
    {
        if (captured) Capture();
        else Release();
    }
}