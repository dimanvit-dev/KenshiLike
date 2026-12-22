using UnityEngine;

/// <summary>
/// T-097: Травмы от падения и обморожения (The Long Dark). Прыжки с высоты и
/// переохлаждение дают травмы, замедляющие движение; нужны лечение и осторожность. Упрощённо:
/// — падение: при приземлении с высоты > 5 м — урон HP (счётчик травм);
/// — обморожение: T-093 уже бьёт по здоровью при тепле 0 — считаем здесь как trauma;
/// — травма: счётчик + уведомление; лечение — бинты (Healing.TryStart) или отдых;
/// — счётчики: падений, обморожений, вылечено.
/// </summary>
public static class FallInjuries
{
    private static int _fallTraumas;    // травм от падения
    private static int _frostTraumas;   // травм от обморожения
    private static int _healed;          // вылечено

    /// <summary>Травм от падения.</summary>
    public static int FallTraumas => _fallTraumas;
    /// <summary>Травм от обморожения.</summary>
    public static int FrostTraumas => _frostTraumas;
    /// <summary>Вылечено.</summary>
    public static int Healed => _healed;

    /// <summary>T-097: падение с высоты — урон и травма (вызывается из PlayerController при приземлении).</summary>
    public static void NoteFall(float height)
    {
        if (height <= 5f) return; // низкое падение — без травм

        _fallTraumas++;
        Debug.Log($"[FallInjuries] падение с {height:0} м: травма #{_fallTraumas}");

        var player = GameObject.Find("Player");
        var combat = player != null ? player.GetComponent<SwordCombat>() : null;
        if (combat != null)
        {
            // Урон: 1 HP за метр высоты свыше 5 м (макс 20)
            float damage = Mathf.Min(20f, height - 5f);
            combat.TakeDamage(damage);
            ControlsHint.Notice($"🦴 Ушиб от падения (−{damage:0} HP)");
        }
    }

    /// <summary>T-097: обморожение — травма (вызывается из Temperature при тепле 0).</summary>
    public static void NoteFrost()
    {
        _frostTraumas++;
        Debug.Log($"[FallInjuries] обморожение: травма #{_frostTraumas}");
    }

    /// <summary>T-097: травма вылечена (вызывается из Healing при использовании бинтов).</summary>
    public static void NoteHealed()
    {
        _healed++;
        Debug.Log($"[FallInjuries] вылечено #{_healed}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _fallTraumas = 0;
        _frostTraumas = 0;
        _healed = 0;
    }
}