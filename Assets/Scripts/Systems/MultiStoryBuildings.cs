using UnityEngine;

/// <summary>
/// T-226: Многоэтажные постройки и подвалы (Kenshi). В лагере и городах можно возводить
/// этажи, лестницы, крыши, стены и подвалы, создавая укрытия, склады и оборонительные
/// рубежи. Упрощённо:
/// — MultiStoryBuildings.AddFloor(): добавить этаж;
/// — счётчики: Floors, Basements.
/// </summary>
public static class MultiStoryBuildings
{
    private static int _floors;
    private static int _basements;

    /// <summary>Этажей возведено.</summary>
    public static int Floors => _floors;
    /// <summary>Подвалов возведено.</summary>
    public static int Basements => _basements;

    /// <summary>T-226: добавить этаж.</summary>
    public static void AddFloor()
    {
        _floors++;
        ControlsHint.Notice("🏗️ Этаж возведён");
        Debug.Log($"[MultiStoryBuildings] этаж #{_floors}");
    }

    /// <summary>T-226: возвести подвал.</summary>
    public static void AddBasement()
    {
        _basements++;
        ControlsHint.Notice("🏗️ Подвал возведён");
        Debug.Log($"[MultiStoryBuildings] подвал #{_basements}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _floors = 0;
        _basements = 0;
    }
}