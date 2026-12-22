using UnityEngine;

/// <summary>
/// T-147: Логова мутантов (S.T.A.L.K.E.R.). В глуши появляются логова ночных мутантов
/// с костями и ценным лутом; зачистка логова даёт награду, но притягивает больше мутантов.
/// Упрощённо:
/// — MutantLairs.Cleanse(): зачистка логова (награда: кости/лут, риск: больше мутантов);
/// — счётчики: Cleansed, LootFound, MutantsSpawned.
/// </summary>
public static class MutantLairs
{
    private static int _cleansed;
    private static int _lootFound;
    private static int _mutantsSpawned;

    /// <summary>Зачищено логов.</summary>
    public static int Cleansed => _cleansed;
    /// <summary>Лута найдено.</summary>
    public static int LootFound => _lootFound;
    /// <summary>Мутантов призвано.</summary>
    public static int MutantsSpawned => _mutantsSpawned;

    /// <summary>T-147: зачистить логово. Возвращает true, если логово зачищено.</summary>
    public static bool Cleanse()
    {
        _cleansed++;
        ControlsHint.Notice("☠️ Логово мутантов зачищено");
        Debug.Log($"[MutantLairs] зачистка #{_cleansed}");

        // Лут: кости/кристалл (50%)
        if (Random.value < 0.5f)
        {
            _lootFound++;
            Inventory.Add("кристалл", 1, false);
            ControlsHint.Notice("💎 Ценный лут найден: +1 кристалл");
        }

        // Притягивание мутантов: 30%
        if (Random.value < 0.3f)
        {
            _mutantsSpawned++;
            Debug.Log($"[MutantLairs] мутанты призваны #{_mutantsSpawned}");
        }
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _cleansed = 0;
        _lootFound = 0;
        _mutantsSpawned = 0;
    }
}