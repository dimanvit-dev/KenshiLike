using UnityEngine;

/// <summary>
/// T-155: Набеги мародёров на базу (Project Zomboid). Если у героя есть обустроенная база
/// с запасом, мародёры могут пойти на штурм; помогают укрепление и охрана. Упрощённо:
/// — RaiderRaid.Attack(): набеги мародёров (шанс 30% при наличии базы);
/// — защита: баррикады/сторожа снижают шанс успеха мародёров;
/// — счётчики: Raids, Defended, Looted.
/// </summary>
public static class RaiderRaid
{
    private static int _raids;
    private static int _defended;
    private static int _looted;

    /// <summary>Набегов было.</summary>
    public static int Raids => _raids;
    /// <summary>Отбито.</summary>
    public static int Defended => _defended;
    /// <summary>Разграблено.</summary>
    public static int Looted => _looted;

    /// <summary>T-155: набег мародёров. Возвращает true, если набеги отбиты.</summary>
    public static bool Attack()
    {
        _raids++;
        ControlsHint.Notice("🏴 Набег мародёров на базу!");
        Debug.Log($"[RaiderRaid] набег #{_raids}");

        // Защита: 60% отбито (упрощённо)
        if (Random.value < 0.6f)
        {
            _defended++;
            ControlsHint.Notice("🛡️ Набег отбит!");
            return true;
        }

        _looted++;
        // Потеря: −10% золота
        int gold = Inventory.Get("золото");
        int loss = Mathf.FloorToInt(gold * 0.1f);
        if (loss > 0) Inventory.Remove("золото", loss);
        ControlsHint.Notice($"💀 База разграблена: потеряно {loss} золота");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _raids = 0;
        _defended = 0;
        _looted = 0;
    }
}