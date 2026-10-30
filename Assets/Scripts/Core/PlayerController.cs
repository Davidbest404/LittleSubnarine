using UnityEngine;

/// <summary>
/// Передвижение игрока от первого лица внутри подлодки.
/// Player — ДОЧЕРНИЙ объект ShakeRoot подлодки. НЕ ИСПОЛЬЗУЕТ CharacterController.
/// Движение — через localPosition, Y фиксирован на уровне пола.
/// Никакой гравитации: упасть некуда.
/// Границы движения — прямоугольник (boundsXZ) плюс опциональная проверка стен через Raycast.
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("Движение")]
    [SerializeField] private float walkSpeed = 3f;

    [Header("Границы движения (половина размеров от центра)")]
    [Tooltip("X — половина ширины, Y — половина длины (по Z). Player не выходит за эти пределы.")]
    [SerializeField] private Vector2 boundsXZ = new Vector2(1.5f, 4f);

    [Header("Обзор")]
    [SerializeField] private float lookSensitivity = 2f;
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private float minPitch = -80f;
    [SerializeField] private float maxPitch = 80f;
    [SerializeField] private float eyeHeight = 1.6f;

    [Header("Коллизии стен (опционально)")]
    [Tooltip("Маска объектов, которые считаются стенами. Если пусто — используются только boundsXZ.")]
    [SerializeField] private LayerMask wallMask;
    [SerializeField] private float playerRadius = 0.3f;
    [SerializeField] private float capsuleHeight = 1.8f;

    /// <summary>Может ли игрок двигаться и вращать камеру. Терминалы ставят false при открытии.</summary>
    public bool CanMove { get; set; } = true;

    private float _pitch;

    private void Awake()
    {
        if (cameraPivot == null)
            Debug.LogError("[PlayerController] Не назначен CameraPivot!");

        if (transform.parent == null)
            Debug.LogError("[PlayerController] Player должен быть дочерним объектом ShakeRoot подлодки!");

        // Выставляем Player на уровень пола
        Vector3 localPos = transform.localPosition;
        localPos.y = 0f;
        transform.localPosition = localPos;

        // Камера на высоте глаз
        if (cameraPivot != null)
            cameraPivot.localPosition = new Vector3(0f, eyeHeight, 0f);
    }

    private void Update()
    {
        if (CanMove)
        {
            HandleLook();
            HandleMovement();
        }
    }

    private void HandleLook()
    {
        if (CursorManager.Instance != null && !CursorManager.Instance.IsCaptured)
            return;

        float sensitivityMod = PlayerStats.Instance != null
            ? PlayerStats.Instance.LookSensitivityMultiplier
            : 1f;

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
            ? PlayerStats.Instance.MovementMultiplier
            : 1f;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 inputDir = (transform.right * h + transform.forward * v);
        if (inputDir.sqrMagnitude > 1f) inputDir.Normalize();

        if (inputDir.sqrMagnitude < 0.0001f) return;

        Vector3 worldMove = inputDir * walkSpeed * speedMod * Time.deltaTime;

        // Переводим мировое движение в локальное пространство родителя (ShakeRoot)
        Vector3 localMove = transform.parent.InverseTransformVector(worldMove);

        Vector3 oldLocalPos = transform.localPosition;
        Vector3 newLocalPos = oldLocalPos + localMove;

        // Ограничение прямоугольной областью
        newLocalPos.x = Mathf.Clamp(newLocalPos.x, -boundsXZ.x, boundsXZ.x);
        newLocalPos.z = Mathf.Clamp(newLocalPos.z, -boundsXZ.y, boundsXZ.y);
        newLocalPos.y = 0f;

        // Проверка столкновений со стенами (если маска задана)
        if (wallMask.value != 0)
        {
            Vector3 candidateWorld = transform.parent.TransformPoint(newLocalPos);
            Vector3 capsuleBottom = candidateWorld + Vector3.up * (playerRadius + 0.1f);
            Vector3 capsuleTop = candidateWorld + Vector3.up * (capsuleHeight - playerRadius - 0.1f);

            if (Physics.CheckCapsule(capsuleBottom, capsuleTop, playerRadius, wallMask,
                QueryTriggerInteraction.Ignore))
            {
                // Пробуем двигаться по осям отдельно — это даёт "скольжение вдоль стены"
                Vector3 tryX = oldLocalPos + new Vector3(localMove.x, 0f, 0f);
                tryX.x = Mathf.Clamp(tryX.x, -boundsXZ.x, boundsXZ.x);
                Vector3 tryXWorld = transform.parent.TransformPoint(tryX);
                if (!Physics.CheckCapsule(
                    tryXWorld + Vector3.up * (playerRadius + 0.1f),
                    tryXWorld + Vector3.up * (capsuleHeight - playerRadius - 0.1f),
                    playerRadius, wallMask, QueryTriggerInteraction.Ignore))
                {
                    newLocalPos = tryX;
                }
                else
                {
                    Vector3 tryZ = oldLocalPos + new Vector3(0f, 0f, localMove.z);
                    tryZ.z = Mathf.Clamp(tryZ.z, -boundsXZ.y, boundsXZ.y);
                    Vector3 tryZWorld = transform.parent.TransformPoint(tryZ);
                    if (!Physics.CheckCapsule(
                        tryZWorld + Vector3.up * (playerRadius + 0.1f),
                        tryZWorld + Vector3.up * (capsuleHeight - playerRadius - 0.1f),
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