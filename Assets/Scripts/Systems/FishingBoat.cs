using UnityEngine;

/// <summary>
/// T-290: Рыбалка с лодки и сетями (Kenshi/Bannerlord). С плота или лодки ловят
/// рыбу удочкой и сетями; крупный улов можно готовить, продавать или обменять,
/// но лодка требует места и защиты. Упрощённо:
/// — FishingBoat.Fish(): ловля рыбы (шанс 70%);
/// — счётчики: Fishes, Caught.
/// </summary>
public static class FishingBoat
{
    private static int _fished;
    private static int _caught;

    /// <summary>Ловля совершено.</summary>
    public static int Fishes => _fished;
    /// <summary>Рыбы поймано.</summary>
    public static int Caught => _caught;

    /// <summary>T-290: ловить рыбу. Возвращает true, если поймал (70%).</summary>
    public static bool Fish()
    {
        _fished++;
        if (Random.value < 0.7f)
        {
            _caught++;
            Inventory.Add("еда", 1, false);
            ControlsHint.Notice("🎣 Рыба поймана!");
            Debug.Log($"[FishingBoat] улов #{_caught}");
            return true;
        }
        Debug.Log("[FishingBoat] пусто");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _fished = 0;
        _caught = 0;
    }
}