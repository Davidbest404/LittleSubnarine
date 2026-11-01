using UnityEngine;

/// <summary>
/// ѕередвижение игрока от первого лица внутри подлодки.
/// Player Ч дочерний объект ShakeRoot подлодки. Ќе использует CharacterController.
/// ƒвижение Ч через localPosition, Y фиксирован на 0.
/// CanMove Ч блокируетс€ при взаимодействии с рычагами.
/// CanLook Ч обычно всегда true (мышь работает).
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("ƒвижение")]
    [SerializeField] private float walkSpeed = 3f;

    [Header("√раницы движени€ (половина размеров от центра)")]
    [SerializeField] private Vector2 boundsXZ = new Vector2(1.5f, 4f);

    [Header("ќбзор")]
    [SerializeField] private float lookSensitivity = 2f;
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private float minPitch = -80f;
    [SerializeField] private float maxPitch = 80f;
    [SerializeField] private float eyeHeight = 1.6f;

    [Header(" оллизии стен (опционально)")]
    [SerializeField] private LayerMask wallMask;
    [SerializeField] private float playerRadius = 0.3f;
    [SerializeField] private float capsuleHeight = 1.8f;

    public bool CanMove { get; set; } = true;
    public bool CanLook { get; set; } = true;

    private float _pitch;

    private void Awake()
    {
        if (cameraPivot == null)
            Debug.LogError("[PlayerController] Ќе назначен CameraPivot!");
        if (transform.parent == null)
            Debug.LogError("[PlayerController] Player должен быть дочерним объектом ShakeRoot подлодки!");

        Vector3 localPos = transform.localPosition;
        localPos.y = 0f;
        transform.localPosition = localPos;

        if (cameraPivot != null)
            cameraPivot.localPosition = new Vector3(0f, eyeHeight, 0f);
    }

    private void Update()
    {
        if (CanLook) HandleLook();
        if (CanMove) HandleMovement();
    }

    private void HandleLook()
    {
        if (CursorManager.Instance != null && !CursorManager.Instance.IsCaptured)
            return;

        float sensitivityMod = PlayerStats.Instance != null
            ? PlayerStats.Instance.LookSensitivityMultiplier : 1f;

        float mouseX = Input.GetAxis("Mouse X") * lookSensitivity * sensitivityMod;
        float mouseY = Input.GetAxis("Mouse Y") * lookSensitivity * sensitivityMod;

        transform.Rotate(Vector3.up * mouseX, Space.Self);

        _pitch = Mathf.Clamp(_pitch - mouseY, minPitch, maxPitch);
        if (cameraPivot != null)
            cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
    }

    private void HandleMovement()
    {
        float speedMod = PlayerStats.Instance != null
            ? PlayerStats.Instance.MovementMultiplier : 1f;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 inputDir = (transform.right * h + transform.forward * v);
        if (inputDir.sqrMagnitude > 1f) inputDir.Normalize();
        if (inputDir.sqrMagnitude < 0.0001f) return;

        Vector3 worldMove = inputDir * walkSpeed * speedMod * Time.deltaTime;
        Vector3 localMove = transform.parent.InverseTransformVector(worldMove);

        Vector3 oldLocalPos = transform.localPosition;
        Vector3 newLocalPos = oldLocalPos + localMove;

        newLocalPos.x = Mathf.Clamp(newLocalPos.x, -boundsXZ.x, boundsXZ.x);
        newLocalPos.z = Mathf.Clamp(newLocalPos.z, -boundsXZ.y, boundsXZ.y);
        newLocalPos.y = 0f;

        if (wallMask.value != 0)
        {
            Vector3 candidateWorld = transform.parent.TransformPoint(newLocalPos);
            Vector3 capBottom = candidateWorld + Vector3.up * (playerRadius + 0.1f);
            Vector3 capTop = candidateWorld + Vector3.up * (capsuleHeight - playerRadius - 0.1f);

            if (Physics.CheckCapsule(capBottom, capTop, playerRadius, wallMask, QueryTriggerInteraction.Ignore))
            {
                Vector3 tryX = oldLocalPos + new Vector3(localMove.x, 0f, 0f);
                tryX.x = Mathf.Clamp(tryX.x, -boundsXZ.x, boundsXZ.x);
                Vector3 tryXW = transform.parent.TransformPoint(tryX);
                if (!Physics.CheckCapsule(
                    tryXW + Vector3.up * (playerRadius + 0.1f),
                    tryXW + Vector3.up * (capsuleHeight - playerRadius - 0.1f),
                    playerRadius, wallMask, QueryTriggerInteraction.Ignore))
                {
                    newLocalPos = tryX;
                }
                else
                {
                    Vector3 tryZ = oldLocalPos + new Vector3(0f, 0f, localMove.z);
                    tryZ.z = Mathf.Clamp(tryZ.z, -boundsXZ.y, boundsXZ.y);
                    Vector3 tryZW = transform.parent.TransformPoint(tryZ);
                    if (!Physics.CheckCapsule(
                        tryZW + Vector3.up * (playerRadius + 0.1f),
                        tryZW + Vector3.up * (capsuleHeight - playerRadius - 0.1f),
                        playerRadius, wallMask, QueryTriggerInteraction.Ignore))
                    {
                        newLocalPos = tryZ;
                    }
                    else
                    {
                        newLocalPos = oldLocalPos;
                    }
                }
            }
        }

        transform.localPosition = newLocalPos;
    }
}