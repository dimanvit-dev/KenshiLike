using UnityEngine;

/// <summary>
/// T-132: Эпидемии и карантин (Project Zomboid). В городе или лагере вспыхивает болезнь:
/// карантин, рост цен на лекарства, просьбы врачей о помощи. Упрощённо:
/// — Epidemics.Outbreak(city): эпидемия (карантин, цены на лекарства ×2);
/// — помощь врачу: награда (золото + репутация);
/// — счётчики: Outbreaks, Quarantines, MedicinePrices.
/// </summary>
public static class Epidemics
{
    private static int _outbreaks;
    private static int _quarantines;
    private static float _medicinePriceMultiplier = 1.0f;

    /// <summary>Вспышек было.</summary>
    public static int Outbreaks => _outbreaks;
    /// <summary>Карантинтов.</summary>
    public static int Quarantines => _quarantines;
    /// <summary>Множитель цен на лекарства.</summary>
    public static float MedicinePriceMultiplier => _medicinePriceMultiplier;

    /// <summary>T-132: эпидемия в городе. Возвращает true, если карантин введён.</summary>
    public static bool Outbreak(string city)
    {
        _outbreaks++;
        _quarantines++;
        _medicinePriceMultiplier = 2.0f;
        ControlsHint.Notice($"🤒 Эпидемия в «{city}»: карантин, лекарства дорожают");
        Debug.Log($"[Epidemics] вспышка #{_outbreaks}: {city}");
        return true;
    }

    /// <summary>T-132: снять карантин (упрощённо: цена возвращается к 1.0).</summary>
    public static void EndOutbreak()
    {
        _medicinePriceMultiplier = 1.0f;
        Debug.Log("[Epidemics] эпидемия окончена, цены нормализованы");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _outbreaks = 0;
        _quarantines = 0;
        _medicinePriceMultiplier = 1.0f;
    }
}