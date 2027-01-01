using UnityEngine;

/// <summary>
/// T-333 (HB13): повозка-транспорт — вместимость повозки/тачки, скорость от загрузки,
/// поломка колёс, ремонт и разгрузка. Интегрируется с существующей тачкой (Handcart T-243):
/// Handcart.Build() создаёт тачку; WagonTransport добавляет повозку (wagon) с грузом,
/// которая замедляет при перегрузе, ломает колёса от неровной дороги и требует ремонта.
/// API: HasWagon, WagonCapacityKg, WagonLoadKg, SpeedMul, BreakWheel(), RepairWheel(), Unload().
/// </summary>
public static class WagonTransport
{
    private const float BaseCapacityKg = 60f;   // базовая вместимость повозки, кг
    private const float WheelBreakChance = 0.02f; // шанс поломки колеса за 100 м неровной дороги
    private const float OverloadSpeedPenalty = 0.7f; // множитель скорости при перегрузе

    private static bool _hasWagon;
    private static float _wagonLoadKg;
    private static int _wheelsBroken;
    private static int _wheelsRepaired;
    private static float _distanceTravelled;
    private static Vector3 _lastPos;
    private static bool _posInitialized;

    /// <summary>Есть ли повозка.</summary>
    public static bool HasWagon => _hasWagon;
    /// <summary>Вместимость повозки, кг (базовая + бонусы от тира маунта/улучшений).</summary>
    public static float WagonCapacityKg => BaseCapacityKg + (MountCarry.HasMount ? MountCarry.CarryBonusKg * 0.5f : 0f);
    /// <summary>Текущий груз повозки, кг.</summary>
    public static float WagonLoadKg => _wagonLoadKg;
    /// <summary>Множитель скорости от загрузки: 1.0 — пусто, 0.7 — перегруз, 0.4 — сломанные колёса.</summary>
    public static float SpeedMul
    {
        get
        {
            if (!_hasWagon) return 1f;
            float load = WagonCapacityKg > 0f ? _wagonLoadKg / WagonCapacityKg : 0f;
            float mul = load <= 1f ? 1f : OverloadSpeedPenalty;
            if (_wheelsBroken > 0) mul *= 0.6f;
            return mul;
        }
    }
    /// <summary>Сломано колёс (счётчик для самопроверки).</summary>
    public static int WheelsBroken => _wheelsBroken;
    /// <summary>Починено колёс (счётчик для самопроверки).</summary>
    public static int WheelsRepaired => _wheelsRepaired;

    /// <summary>Получить повозку (вызывается при покупке/крафте повозки или при создании тачки).</summary>
    public static void AcquireWagon(bool silent = false)
    {
        if (_hasWagon) { if (!silent) ControlsHint.Notice("Повозка уже есть"); return; }
        _hasWagon = true;
        _wagonLoadKg = 0f;
        _wheelsBroken = 0;
        _posInitialized = false;
        if (!silent) ControlsHint.Notice($"Повозка получена: вместимость {WagonCapacityKg:0} кг");
        Debug.Log($"[WagonTransport] повозка получена, вместимость={WagonCapacityKg:0} кг");
    }

    /// <summary>Загрузить груз в повозку: проверяет вместимость, обновляет скорость.</summary>
    public static bool Load(float kg, bool silent = false)
    {
        if (!_hasWagon) { if (!silent) ControlsHint.Notice("Сначала получите повозку"); return false; }
        if (kg <= 0f) { if (!silent) ControlsHint.Notice("Груз пуст"); return false; }
        _wagonLoadKg += kg;
        if (_wagonLoadKg > WagonCapacityKg && !silent)
            ControlsHint.Notice($"Перегруз повозки: {_wagonLoadKg:0}/{WagonCapacityKg:0} кг — скорость снижена");
        Debug.Log($"[WagonTransport] загружено {kg:0} кг, всего {_wagonLoadKg:0}/{WagonCapacityKg:0} кг");
        return true;
    }

    /// <summary>Разгрузить всё: груз → 0, скорость → базовая.</summary>
    public static void Unload(bool silent = false)
    {
        if (!_hasWagon) return;
        float unloaded = _wagonLoadKg;
        _wagonLoadKg = 0f;
        if (!silent) ControlsHint.Notice($"Повозка разгружена: {unloaded:0} кг выгружено");
        Debug.Log($"[WagonTransport] разгрузка: {unloaded:0} кг");
    }

    /// <summary>Сломать колесо: вызывается от颠簸/ударов/перегруза.</summary>
    public static void BreakWheel(bool silent = false)
    {
        if (!_hasWagon) return;
        _wheelsBroken++;
        if (!silent) ControlsHint.Notice($"Колесо повозки сломано (всего {WheelsBroken}) — нужен ремонт");
        Debug.Log($"[WagonTransport] колесо сломано #{WheelsBroken}");
    }

    /// <summary>Починить колесо: тратит 1 «дерево» или 1 «доска T1».</summary>
    public static bool RepairWheel(bool silent = false)
    {
        if (!_hasWagon || WheelsBroken == 0) { if (!silent) ControlsHint.Notice("Колёса целы или повозки нет"); return false; }
        string woodItem = Inventory.Get("дерево") > 0 ? "дерево" : (Inventory.Get("доска T1") > 0 ? "доска T1" : null);
        if (woodItem == null)
        {
            if (!silent) ControlsHint.Notice("Для ремонта колеса нужно дерево или доска T1");
            return false;
        }
        Inventory.Remove(woodItem, 1);
        _wheelsBroken--;
        _wheelsRepaired++;
        if (!silent) ControlsHint.Notice($"Колесо починено ({woodItem}): осталось сломано {WheelsBroken}");
        Debug.Log($"[WagonTransport] колесо починено, осталось {WheelsBroken}");
        return true;
    }

    /// <summary>Тик движения: отслеживает дистанцию, шанс поломки колеса от неровной дороги.</summary>
    public static void Tick(Vector3 playerPos, bool moving)
    {
        if (!_hasWagon || !moving) { _posInitialized = false; return; }
        if (!_posInitialized) { _lastPos = playerPos; _posInitialized = true; return; }
        float dist = Vector3.Distance(playerPos, _lastPos);
        _lastPos = playerPos;
        _distanceTravelled += dist;
        // Шанс поломки колеса: 2% за 100 м неровной дороги (упрощённо — за 100 м пройдённого расстояния)
        if (dist > 0f && Random.value < WheelBreakChance * (dist / 100f))
            BreakWheel();
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _hasWagon = false;
        _wagonLoadKg = 0f;
        _wheelsBroken = 0;
        _wheelsRepaired = 0;
        _distanceTravelled = 0f;
        _posInitialized = false;
    }

    /// <summary>T-340: восстановление состояния повозки из сохранения.</summary>
    public static void RestoreState(bool hasWagon, float loadKg, int wheelsBroken)
    {
        _hasWagon = hasWagon;
        _wagonLoadKg = loadKg;
        _wheelsBroken = wheelsBroken;
        _posInitialized = false;
    }
}