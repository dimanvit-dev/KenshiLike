using UnityEngine;

/// <summary>
/// T-149: Старые карты и тайные координаты (S.T.A.L.K.E.R.). В находках попадаются
/// обрывки карт и координаты тайников; по ним можно искать схроны. Упрощённо:
/// — OldMaps.Decrypt(): расшифровать карту (шанс 50%: координаты получены);
/// — поиск схрона по координатам (StashCaches integration);
/// — счётчики: Decrypted, CoordinatesFound, StashesFound.
/// </summary>
public static class OldMaps
{
    private static int _decrypted;
    private static int _coordinatesFound;
    private static int _stashesFound;

    /// <summary>Карт расшифровано.</summary>
    public static int Decrypted => _decrypted;
    /// <summary>Координат найдено.</summary>
    public static int CoordinatesFound => _coordinatesFound;
    /// <summary>Схронов найдено.</summary>
    public static int StashesFound => _stashesFound;

    /// <summary>T-149: расшифровать старую карту. Возвращает true, если координаты получены.</summary>
    public static bool Decrypt()
    {
        _decrypted++;

        // Шанс 50%: координаты получены
        if (Random.value < 0.5f)
        {
            _coordinatesFound++;
            ControlsHint.Notice("🗺️ Координаты схрона получены!");
            Debug.Log($"[OldMaps] координаты #{_coordinatesFound}");
            return true;
        }

        ControlsHint.Notice("🗺️ Карта повреждена — координаты нечитаемы");
        Debug.Log($"[OldMaps] карта расшифрована без результата #{_decrypted}");
        return false;
    }

    /// <summary>T-149: найти схрон по координатам (интеграция со StashCaches).</summary>
    public static void NoteStashFound()
    {
        _stashesFound++;
        ControlsHint.Notice($"📦 Схрон найден (всего {_stashesFound})");
        Debug.Log($"[OldMaps] схрон найден #{_stashesFound}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _decrypted = 0;
        _coordinatesFound = 0;
        _stashesFound = 0;
    }
}