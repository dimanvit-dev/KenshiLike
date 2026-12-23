using UnityEngine;

/// <summary>
/// T-116: Вербовка пленных (Mount & Blade). После боя сдавшемуся бандиту можно предложить
/// вступить в отряд за еду и плату; новичок слабее и дешевле, но может предать при
/// первом же серьёзном бою. Упрощённо:
/// — PrisonerRecruit.Recruit(): завербовать сдавшегося бандита (тратит еду + золото);
/// — новичок: уровень 1, лояльность низкая (шанс предательства 20% в бою);
/// — счётчики: Recruited, Betrayals.
/// </summary>
public static class PrisonerRecruit
{
    private static int _recruited;
    private static int _betrayals;

    /// <summary>Завербовано.</summary>
    public static int Recruited => _recruited;
    /// <summary>Предательств.</summary>
    public static int Betrayals => _betrayals;

    /// <summary>T-116: завербовать пленного бандита. Возвращает true, если успешно.</summary>
    public static bool Recruit()
    {
        // Требуется еда (сытость героя > 0) и золото (плата новичку: 30)
        if (Hunger.Value <= 0) { ControlsHint.Notice("🍖 Вербовка: герой голоден"); return false; }
        if (Inventory.Get("золото") < 30) { ControlsHint.Notice("💰 Вербовка: нужно 30 золота"); return false; }

        Inventory.Remove("золото", 30);
        _recruited++;
        ControlsHint.Notice($"🤝 Новобранец завербован (всего {_recruited})");
        Debug.Log($"[PrisonerRecruit] завербован #{_recruited}: −30 золота");

        // Шанс предательства 20% (упрощённо: сразу проверяем)
        if (Random.value < 0.2f)
        {
            _betrayals++;
            ControlsHint.Notice("🗡️ Новобранец предал в бою!");
            Debug.Log($"[PrisonerRecruit] предательство #{_betrayals}");
        }
        return true;
    }

    /// <summary>T-116: зафиксировать предательство (вызывается из Bandit при сдаче).</summary>
    public static void NoteBetrayal()
    {
        _betrayals++;
        Debug.Log($"[PrisonerRecruit] предательство #{_betrayals}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _recruited = 0;
        _betrayals = 0;
    }
}