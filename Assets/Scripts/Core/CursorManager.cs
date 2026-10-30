using UnityEngine;

/// <summary>
/// ”правл€ет захватом курсора.
/// —тарт Ч захвачен и скрыт.
/// ESC Ч отпустить (только отпускает, не переключает).
///  лик Ћ ћ при отпущенном курсоре Ч захватить обратно.
/// “ерминалы могут принудительно управл€ть через SetCaptured().
/// </summary>
public class CursorManager : MonoBehaviour
{
    public static CursorManager Instance { get; private set; }

    [Header("Ќастройки")]
    [SerializeField] private bool captureOnStart = true;
    [SerializeField] private bool releaseOnEscape = true;
    [SerializeField] private bool recaptureOnClick = true;

    private bool _isCaptured;

    /// <summary>—осто€ние: true Ч курсор захвачен игрой.</summary>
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
        // ESC Ч только отпускает. ≈сли уже отпущен Ч ничего не делает.
        if (releaseOnEscape && Input.GetKeyDown(KeyCode.Escape))
        {
            if (_isCaptured) Release();
            return;
        }

        //  лик при отпущенном курсоре Ч захватить.
        if (recaptureOnClick && !_isCaptured && Input.GetMouseButtonDown(0))
        {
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