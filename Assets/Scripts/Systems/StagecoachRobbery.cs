using UnityEngine;

/// <summary>
/// T-282: Ограбление дилижанса (Bannerlord). На дорогах ходят дилижансы и караваны
/// с пассажирами и грузом; их можно ограбить или защитить, а свидетели и погоня
/// осложняют дело. Упрощённо:
/// — StagecoachRobbery.Raid(): ограбить дилижанс (шанс 50%; погоня 30%);
/// — счётчики: Raided, Chased.
/// </summary>
public static class StagecoachRobbery
{
    private static int _raided;
    private static int _chased;
    private static int _lootTaken;

    /// <summary>Дилижансов ограблено.</summary>
    public static int Raided => _raided;
    /// <summary>Погонь.</summary>
    public static int Chased => _chased;
    /// <summary>Лута получено.</summary>
    public static int LootTaken => _lootTaken;

    /// <summary>T-282: ограбить дилижанс. Возвращает true, если ограблен (50%).</summary>
    public static bool Raid()
    {
        if (Random.value < 0.5f)
        {
            _raided++;
            int gold = Random.Range(40, 150);
            Inventory.Add("золото", gold, false);
            _lootTaken += gold;
            ControlsHint.Notice($"💰 Дилижанс ограблен: +{gold} золота");
            Debug.Log($"[StagecoachRobbery] ограбление #{_raided}: +{gold}");
            // Погоня: 30%
            if (Random.value < 0.3f)
            {
                _chased++;
                ControlsHint.Notice("🐎 Погоня началась!");
                Debug.Log($"[StagecoachRobbery] погоня #{_chased}");
            }
            return true;
        }
        Debug.Log("[StagecoachRobbery] ограбление провалено");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _raided = 0;
        _chased = 0;
        _lootTaken = 0;
    }
}