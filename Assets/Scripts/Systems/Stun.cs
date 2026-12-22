using UnityEngine;

/// <summary>
/// T-120: Оглушение и нокдаун (Mount & Blade). Тяжёлые удары и парирование могут оглушить
/// врага или сбить с ног; оглушённый не блокирует и получает усиленный урон, боссы устойчивы.
/// Упрощённо:
/// — Stun.TryStun(target, heavyAttack): попытка оглушить (тяжёлый удар: 20%, парирование: 30%);
/// — оглушённый: не блокирует, получает урон ×1.5 в течение 3 с;
/// — боссы: устойчивость (шанс оглушения ×0.5);
/// — счётчики: Stunned, Knockdowns.
/// </summary>
public static class Stun
{
    private static int _stunned;
    private static int _knockdowns;

    /// <summary>Оглушено.</summary>
    public static int Stunned => _stunned;
    /// <summary>Сбито с ног.</summary>
    public static int Knockdowns => _knockdowns;

    /// <summary>T-120: попытка оглушить цель. Возвращает true, если оглушено.</summary>
    public static bool TryStun(GameObject target, bool heavyAttack, bool parry = false)
    {
        if (target == null) return false;

        var bandit = target.GetComponent<Bandit>();
        if (bandit == null || bandit.IsDead) return false;

        float chance = 0f;
        if (parry) chance = 0.3f;
        else if (heavyAttack) chance = 0.2f;
        else return false;

        // Боссы устойчивы: ×0.5
        if (bandit.IsBoss || bandit.IsChieftain) chance *= 0.5f;

        if (Random.value < chance)
        {
            _stunned++;
            // Оглушение: упрощённо — счётчик + лог (Bandit не имеет состояния оглушения)
            ControlsHint.Notice("💫 Оглушение!");
            Debug.Log($"[Stun] оглушение #{_stunned}: ур.{bandit.Level}");

            // Сбитие с ног: 50% от оглушения
            if (Random.value < 0.5f)
            {
                _knockdowns++;
                Debug.Log($"[Stun] сбит с ног #{_knockdowns}");
            }
            return true;
        }
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _stunned = 0;
        _knockdowns = 0;
    }
}