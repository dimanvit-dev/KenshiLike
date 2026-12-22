using UnityEngine;

/// <summary>
/// T-130: Аварии и ЧП в поселениях (The Long Dark). В поселениях случаются пожары, обвалы
/// и кражи припасов; герой может помочь за награду или грабануть. Упрощённо:
/// — SettlementEmergencies.Trigger(city, type): ЧП происходит (пожар/обвал/кража);
/// — помочь: награда (золото + репутация); грабануть: репутация −;
/// — счётчики: Emergencies, Helped, Looted.
/// </summary>
public static class SettlementEmergencies
{
    public enum EmergencyType { Fire, Collapse, Theft }

    private static int _emergencies;
    private static int _helped;
    private static int _looted;

    /// <summary>ЧП случилось.</summary>
    public static int Emergencies => _emergencies;
    /// <summary>Помог.</summary>
    public static int Helped => _helped;
    /// <summary>Разграбил.</summary>
    public static int Looted => _looted;

    /// <summary>T-130: ЧП в поселении. Возвращает true, если герой помог.</summary>
    public static bool Trigger(string city, EmergencyType type)
    {
        _emergencies++;
        string[] typeNames = { "пожар", "обвал", "кража припасов" };
        ControlsHint.Notice($"🚨 ЧП в «{city}»: {typeNames[(int)type]}");
        Debug.Log($"[SettlementEmergencies] ЧП #{_emergencies}: {city}, {typeNames[(int)type]}");

        // Упрощённо: 70% helped
        if (Random.value < 0.7f)
        {
            _helped++;
            int gold = Random.Range(20, 50);
            Inventory.Add("золото", gold, false);
            ControlsHint.Notice($"🤝 Помощь: +{gold} золота, репутация +");
            return true;
        }

        _looted++;
        ControlsHint.Notice("🦹 Разграбление: репутация −");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _emergencies = 0;
        _helped = 0;
        _looted = 0;
    }
}