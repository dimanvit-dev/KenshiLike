using UnityEngine;

/// <summary>
/// T-246: Погреб и холодный склад (Kenshi/Bannerlord). Вырытый погреб или ледник
/// замедляет порчу продуктов и сохраняет запасы; нужны сухое место, лёд или прохлада
/// и защита от воров. Упрощённо:
/// — ColdStorage.Dig(): вырыть погреб;
/// — счётчики: Dug, Stored.
/// </summary>
public static class ColdStorage
{
    private static int _dug;
    private static int _stored;

    /// <summary>Погребов вырыто.</summary>
    public static int Dug => _dug;
    /// <summary>Запасов сохранено.</summary>
    public static int Stored => _stored;

    /// <summary>T-246: вырыть погреб.</summary>
    public static void Dig()
    {
        _dug++;
        ControlsHint.Notice("🕳️ Погреб вырыт: продукты сохраняются");
        Debug.Log($"[ColdStorage] погреб #{_dug}");
    }

    /// <summary>T-246: сохранить запасы.</summary>
    public static void Store()
    {
        _stored++;
        Debug.Log($"[ColdStorage] сохранено #{_stored}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _dug = 0;
        _stored = 0;
    }
}