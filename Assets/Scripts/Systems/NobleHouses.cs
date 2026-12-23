using UnityEngine;

/// <summary>
/// T-141: Дворянские дома и наследники (Mount & Blade). Городами управляют дома
/// с правителями и наследниками; можно влиять на наследование, помогать или интриговать.
/// Упрощённо:
/// — NobleHouses.Influence(house, action): влияние на дом (поддержка/интрига/нейтралитет);
/// — последствия: репутация дома ±, наследники (счётчики);
/// — счётчики: Influences, byAction.
/// </summary>
public static class NobleHouses
{
    public enum InfluenceAction { Support, Intrigue, Neutral }

    private static int _supports;
    private static int _intrigues;
    private static int _neutrals;
    private static int _successionChanges;

    /// <summary>Поддержек.</summary>
    public static int Supports => _supports;
    /// <summary>Интриг.</summary>
    public static int Intrigues => _intrigues;
    /// <summary>Нейтралитетов.</summary>
    public static int Neutrals => _neutrals;
    /// <summary>Изменений наследования.</summary>
    public static int SuccessionChanges => _successionChanges;

    /// <summary>T-141: влияние на дворянский дом. Возвращает true, если действие состоялось.</summary>
    public static bool Influence(string houseName, InfluenceAction action)
    {
        switch (action)
        {
            case InfluenceAction.Support:
                _supports++;
                ControlsHint.Notice($"🤝 Поддержка дома «{houseName}»: репутация +");
                break;
            case InfluenceAction.Intrigue:
                _intrigues++;
                // Интрига: 40% успех (смена наследования)
                if (Random.value < 0.4f)
                {
                    _successionChanges++;
                    ControlsHint.Notice($"🗡️ Интрига удалась: наследование изменено в «{houseName}»");
                }
                else
                {
                    ControlsHint.Notice("🗡️ Интрига провалена: репутация −");
                }
                break;
            case InfluenceAction.Neutral:
                _neutrals++;
                Debug.Log($"[NobleHouses] нейтралитет: {houseName}");
                break;
        }

        Debug.Log($"[NobleHouses] влияние: {houseName}, {action}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _supports = 0;
        _intrigues = 0;
        _neutrals = 0;
        _successionChanges = 0;
    }
}