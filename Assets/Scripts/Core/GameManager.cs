using UnityEngine;

/// <summary>
/// Центральный менеджер. Пока пустой каркас — будет обрастать
/// системами паузы, сохранений и т.д.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        Debug.Log("[GameManager] Игра запущена.");
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1)) GameDifficulty.SetMode(DifficultyMode.Casual);
        if (Input.GetKeyDown(KeyCode.F2)) GameDifficulty.SetMode(DifficultyMode.Expert);
    }
}