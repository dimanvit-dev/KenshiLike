using UnityEngine;

/// <summary>
/// T-268: Тайные общества и заговоры (Bannerlord). В городах действуют тайные общества
/// и заговорщики; можно вступить, разоблачить или сорвать их планы, получая влияние
/// и врагов. Упрощённо:
/// — SecretSocieties.Join(): вступить;
/// — SecretSocieties.Expose(): разоблачить;
/// — SecretSocieties.Sabotage(): сорвать планы;
/// — счётчики: Joined, Exposed, Sabotaged.
/// </summary>
public static class SecretSocieties
{
    private static int _joined;
    private static int _exposed;
    private static int _sabotaged;

    /// <summary>Вступил.</summary>
    public static int Joined => _joined;
    /// <summary>Разоблачил.</summary>
    public static int Exposed => _exposed;
    /// <summary>Сорвал.</summary>
    public static int Sabotaged => _sabotaged;

    /// <summary>T-268: вступить в тайное общество.</summary>
    public static void Join()
    {
        _joined++;
        ControlsHint.Notice("🤫 Вступление в тайное общество");
        Debug.Log($"[SecretSocieties] вступление #{_joined}");
    }

    /// <summary>T-268: разоблачить заговорщиков.</summary>
    public static void Expose()
    {
        _exposed++;
        ControlsHint.Notice("🔍 Заговор разоблачён");
        Debug.Log($"[SecretSocieties] разоблачение #{_exposed}");
    }

    /// <summary>T-268: сорвать планы заговорщиков.</summary>
    public static void Sabotage()
    {
        _sabotaged++;
        ControlsHint.Notice("💥 Планы заговорщиков сорваны");
        Debug.Log($"[SecretSocieties] срыв #{_sabotaged}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _joined = 0;
        _exposed = 0;
        _sabotaged = 0;
    }
}