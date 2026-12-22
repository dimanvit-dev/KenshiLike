using UnityEngine;

/// <summary>
/// T-117: Переправы и паромы (The Long Dark). У рек и прудов появляются платные паромы
/// и плоты: переправа с грузом и животными, охрана от речных бандитов; плот можно
/// затопить или починить. Упрощённо:
/// — Fords.Cross(pos, hasCargo): переправа (платба 10 золота, риск нападения речных бандитов 20%);
/// — счётчики: Crossings, Raids, PlatsBuilt.
/// </summary>
public static class Fords
{
    private static int _crossings;
    private static int _raids;
    private static int _platsBuilt;

    /// <summary>Переправ сделано.</summary>
    public static int Crossings => _crossings;
    /// <summary>Нападений речных бандитов.</summary>
    public static int Raids => _raids;
    /// <summary>Плотов построено.</summary>
    public static int PlatsBuilt => _platsBuilt;

    /// <summary>T-117: переправа. Возвращает true, если переправа состоялась.</summary>
    public static bool Cross(Vector3 pos, bool hasCargo = false)
    {
        // Платба: 10 золота (если есть)
        if (Inventory.Get("золото") >= 10)
        {
            Inventory.Remove("золото", 10);
        }

        _crossings++;

        // Риск нападения речных бандитов: 20% (если с грузом — 30%)
        float raidChance = hasCargo ? 0.3f : 0.2f;
        if (Random.value < raidChance)
        {
            _raids++;
            ControlsHint.Notice("🏴 Нападение речных бандитов при переправе!");
            Debug.Log($"[Fords] нападение #{_raids} при переправе #{_crossings}");
            return false;
        }

        ControlsHint.Notice($"⛵ Переправа удалась (всего {_crossings})");
        Debug.Log($"[Fords] переправа #{_crossings}: ({pos.x:0}, {pos.z:0})");
        return true;
    }

    /// <summary>T-117: построить плот (упрощённо: счётчик).</summary>
    public static void BuildPlat()
    {
        _platsBuilt++;
        Debug.Log($"[Fords] плот построен #{_platsBuilt}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _crossings = 0;
        _raids = 0;
        _platsBuilt = 0;
    }
}