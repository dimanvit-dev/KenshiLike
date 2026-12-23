using UnityEngine;

/// <summary>
/// T-230: Могилы и склепы (Kenshi). Павших спутников и героев можно достойно похоронить
/// в могиле или склепе; памятники хранят память, влияют на мораль и легенды. Упрощённо:
/// — Graves.Bury(): похоронить павшего;
/// — счётчики: Buried, Memorials.
/// </summary>
public static class Graves
{
    private static int _buried;
    private static int _memorials;

    /// <summary>Похоронено.</summary>
    public static int Buried => _buried;
    /// <summary>Памятников поставлено.</summary>
    public static int Memorials => _memorials;

    /// <summary>T-230: похоронить павшего.</summary>
    public static void Bury()
    {
        _buried++;
        ControlsHint.Notice("🪦 Павший похоронен с почестями");
        Debug.Log($"[Graves] могила #{_buried}");
    }

    /// <summary>T-230: поставить памятник.</summary>
    public static void AddMemorial()
    {
        _memorials++;
        ControlsHint.Notice("🗿 Памятник установлен");
        Debug.Log($"[Graves] памятник #{_memorials}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _buried = 0;
        _memorials = 0;
    }
}