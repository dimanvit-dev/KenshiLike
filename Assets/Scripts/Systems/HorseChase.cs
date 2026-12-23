using UnityEngine;

/// <summary>
/// T-289: Конные погони и перехваты (Bannerlord). Верхом можно догонять курьеров
/// и караваны, арканить или сбивать всадников и отбирать груз; нужны выносливая
/// лошадь и сноровка. Упрощённо:
/// — HorseChase.Chase(): погоня и перехват (шанс 60%);
/// — счётчики: Chased, Caught.
/// </summary>
public static class HorseChase
{
    private static int _chased;
    private static int _caught;
    private static int _lootTaken;

    /// <summary>Погонь начато.</summary>
    public static int Chased => _chased;
    /// <summary>Перехвачено.</summary>
    public static int Caught => _caught;
    /// <summary>Груза отобрано.</summary>
    public static int LootTaken => _lootTaken;

    /// <summary>T-289: погоня и перехват. Возвращает true, если перехвачен (60%).</summary>
    public static bool Chase()
    {
        _chased++;
        if (Random.value < 0.6f)
        {
            _caught++;
            int gold = Random.Range(20, 80);
            Inventory.Add("золото", gold, false);
            _lootTaken += gold;
            ControlsHint.Notice($"🐎 Перехват удался: +{gold} золота");
            Debug.Log($"[HorseChase] перехват #{_caught}: +{gold}");
            return true;
        }
        Debug.Log("[HorseChase] цель ушла");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _chased = 0;
        _caught = 0;
        _lootTaken = 0;
    }
}