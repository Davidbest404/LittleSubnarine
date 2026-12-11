using System;

public static class InventoryTracker
{
    public static int FoodCount { get; private set; }
    public static bool HasInfiniteFood { get; private set; }
    public static int TorpedoCount { get; private set; }

    public static event Action OnChanged;

    public static void AddFood(int delta)
    {
        FoodCount = Math.Max(0, FoodCount + delta);
        OnChanged?.Invoke();
    }

    public static void SetInfiniteFood(bool v)
    {
        HasInfiniteFood = v;
        OnChanged?.Invoke();
    }

    public static void SetTorpedoes(int count)
    {
        TorpedoCount = Math.Max(0, count);
        OnChanged?.Invoke();
    }

    public static bool TryConsumeTorpedo()
    {
        if (TorpedoCount <= 0) return false;
        TorpedoCount--;
        OnChanged?.Invoke();
        return true;
    }
}