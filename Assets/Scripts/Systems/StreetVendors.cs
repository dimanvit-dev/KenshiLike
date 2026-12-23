using UnityEngine;

/// <summary>
/// T-273: Уличные торговцы с ротацией (Kenshi/Bannerlord). Каждый день уличные торговцы
/// выставляют новый набор товаров, редких находок и слухов; удача и репутация влияют
/// на ассортимент. Упрощённо:
/// — StreetVendors.Refresh(): обновить ассортимент;
/// — счётчики: Refreshed, RareFound.
/// </summary>
public static class StreetVendors
{
    private static int _refreshed;
    private static int _rareFound;

    /// <summary>Ротаций ассортимента.</summary>
    public static int Refreshed => _refreshed;
    /// <summary>Редких находок.</summary>
    public static int RareFound => _rareFound;

    /// <summary>T-273: обновить ассортимент торговца.</summary>
    public static void Refresh()
    {
        _refreshed++;
        Debug.Log($"[StreetVendors] ротация #{_refreshed}");
        // Редкая находка: 25%
        if (Random.value < 0.25f)
        {
            _rareFound++;
            ControlsHint.Notice("✨ Редкая находка у торговца!");
            Debug.Log($"[StreetVendors] редкость #{_rareFound}");
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _refreshed = 0;
        _rareFound = 0;
    }
}