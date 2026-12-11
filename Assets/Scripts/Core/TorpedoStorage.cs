using UnityEngine;

public class TorpedoStorage : MonoBehaviour
{
    public static TorpedoStorage Instance { get; private set; }

    [SerializeField] private int count = 6;

    public int Count => count;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start() => InventoryTracker.SetTorpedoes(count);

    public bool TryConsume()
    {
        if (count <= 0) return false;
        count--;
        InventoryTracker.SetTorpedoes(count);
        return true;
    }

    public void Reload(int amount)
    {
        count = amount;
        InventoryTracker.SetTorpedoes(count);
    }
}