using UnityEngine;

/// <summary>
/// T-098: Импровизированное убежище и костёр (The Long Dark). Снежные и лесные укрытия,
/// растопка, факелы и кипячение воды из подручных материалов. Упрощённо:
/// — убежище: игрок может «построить» простое убежище (ткань 2 + верёвка 1) — точка укрытия
///   (костёр рядом + защита от погоды);
/// — счётчики: убежищ построено, костров разведено, воды кипячено;
/// — связка с T-050 (импровизация факела) и T-019 (костры).
/// </summary>
public static class ImprovisedShelter
{
    private static int _sheltersBuilt;   // убежищ построено
    private static int _firesLit;         // костров разведено
    private static int _waterBoiled;      // воды кипячено

    /// <summary>Убежищ построено.</summary>
    public static int SheltersBuilt => _sheltersBuilt;
    /// <summary>Костров разведено.</summary>
    public static int FiresLit => _firesLit;
    /// <summary>Воды кипячено.</summary>
    public static int WaterBoiled => _waterBoiled;

    /// <summary>T-098: построить простое убежище (ткань 2 + верёвка 1). Возвращает true, если ресурсы есть.</summary>
    public static bool BuildShelter()
    {
        if (Inventory.Get("ткань") >= 2 && Inventory.Get("верёвка") >= 1)
        {
            Inventory.Remove("ткань", 2);
            Inventory.Remove("верёвка", 1);
            _sheltersBuilt++;
            ControlsHint.Notice($"🏕️ Убежище построено (всего {_sheltersBuilt})");
            Debug.Log($"[ImprovisedShelter] убежище #{_sheltersBuilt}");
            return true;
        }
        ControlsHint.Notice("❌ Нужно: ткань 2 + верёвка 1");
        return false;
    }

    /// <summary>T-098: костёр разведён (вызывается из костровой системы).</summary>
    public static void NoteFireLit()
    {
        _firesLit++;
        Debug.Log($"[ImprovisedShelter] костёр #{_firesLit}");
    }

    /// <summary>T-098: вода кипячена (вызывается у костра).</summary>
    public static void NoteWaterBoiled()
    {
        _waterBoiled++;
        Debug.Log($"[ImprovisedShelter] вода кипячена #{_waterBoiled}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _sheltersBuilt = 0;
        _firesLit = 0;
        _waterBoiled = 0;
    }
}