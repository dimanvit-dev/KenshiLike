using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-362 (HB18): модульные постройки убежища — модули (склад, кузница, ферма, казарма,
/// часовня, мастерская, стойло) с ценой, временем постройки, эффектами и требованиями тира.
/// API: BuildModule(kind), RemoveModule(kind), ActiveModules(), ModuleCount(), BuildTime(kind).
/// Интегрируется с HideoutTiers (T-361): лимит слотов модулей от тира убежища.
/// </summary>
public static class HideoutModules
{
    public enum ModuleKind { Storage, Forge, Farm, Barracks, Chapel, Workshop, Stable }

    public class Module
    {
        public ModuleKind kind;
        public float builtAt;      // Time.time постройки
        public float buildTime;    // время постройки (сек)
        public bool completed;     // достроен ли (время вышло)
    }

    private static readonly List<Module> _modules = new List<Module>();
    private static int _builtCount;
    private static int _removedCount;

    /// <summary>Сколько модулей построено (для самопроверки).</summary>
    public static int BuiltCount => _builtCount;
    /// <summary>Сколько модулей удалено (для самопроверки).</summary>
    public static int RemovedCount => _removedCount;

    /// <summary>Описание модуля: (название, цена золота, время постройки, требование тира, эффект).</summary>
    public static (string name, int goldCost, float buildTime, int requiredTier, string effect) ModuleInfo(ModuleKind kind)
    {
        switch (kind)
        {
            case ModuleKind.Storage: return ("Склад", 50, 30f, 1, "+50 кг вместимости");
            case ModuleKind.Forge: return ("Кузница", 100, 60f, 2, "+10% к урону оружием");
            case ModuleKind.Farm: return ("Ферма", 80, 45f, 1, "+5 еды/день");
            case ModuleKind.Barracks: return ("Казарма", 150, 90f, 3, "+2 рабочих слота");
            case ModuleKind.Chapel: return ("Часовня", 120, 75f, 2, "+10% к лечению");
            case ModuleKind.Workshop: return ("Мастерская", 130, 80f, 3, "+10% к шансу крафта");
            case ModuleKind.Stable: return ("Стойло", 110, 60f, 2, "+1 маунт");
            default: return ("???", 0, 0f, 99, "");
        }
    }

    /// <summary>Активные модули (построенные и достроенные).</summary>
    public static List<Module> ActiveModules()
    {
        // Обновляем статус достроенности
        foreach (var m in _modules)
            if (!m.completed && Time.time >= m.builtAt + m.buildTime)
                m.completed = true;
        return _modules.FindAll(m => m.completed);
    }

    /// <summary>Количество активных модулей данного типа.</summary>
    public static int ModuleCount(ModuleKind kind)
    {
        return ActiveModules().FindAll(m => m.kind == kind).Count;
    }

    /// <summary>Время постройки модуля (сек).</summary>
    public static float BuildTime(ModuleKind kind) => ModuleInfo(kind).buildTime;

    /// <summary>Построить модуль: проверить тир убежища, золото, слоты; списать золото, добавить модуль.</summary>
    public static bool BuildModule(ModuleKind kind, bool silent = false)
    {
        var (name, goldCost, buildTime, requiredTier, effect) = ModuleInfo(kind);
        int hideoutTier = HideoutTiers.CurrentTier;

        // Проверка тира убежища
        if (hideoutTier < requiredTier)
        {
            if (!silent) ControlsHint.Notice($"{name} требует убежище T{requiredTier} (сейчас T{hideoutTier})");
            return false;
        }

        // Проверка золота
        if (Inventory.Get("золото") < goldCost)
        {
            if (!silent) ControlsHint.Notice($"Не хватает золота для {name}: нужно {goldCost}, есть {Inventory.Get("золото")}");
            return false;
        }

        // Проверка лимита слотов (упрощённо: один модуль каждого типа, кроме склада/фермы — до 3)
        int limit = (kind == ModuleKind.Storage || kind == ModuleKind.Farm) ? 3 : 1;
        if (ModuleCount(kind) >= limit)
        {
            if (!silent) ControlsHint.Notice($"Лимит модулей «{name}» исчерпан ({limit})");
            return false;
        }

        Inventory.Remove("золото", goldCost);
        _modules.Add(new Module
        {
            kind = kind,
            builtAt = Time.time,
            buildTime = buildTime,
            completed = false // время постройки ещё не вышло
        });
        _builtCount++;
        if (!silent) ControlsHint.Notice($"{name} строится ({buildTime:0} с, цена {goldCost} золота)");
        Debug.Log($"[HideoutModules] {name} начат: цена {goldCost}, время {buildTime:0} с, тир {hideoutTier}");
        return true;
    }

    /// <summary>Удалить модуль: вернуть 50% цены, удалить из активных.</summary>
    public static bool RemoveModule(ModuleKind kind, bool silent = false)
    {
        var active = ActiveModules();
        Module module = active.Find(m => m.kind == kind);
        if (module == null)
        {
            if (!silent) ControlsHint.Notice("Модуль не найден или не достроен");
            return false;
        }

        var (_, goldCost, _, _, _) = ModuleInfo(kind);
        int refund = Mathf.RoundToInt(goldCost * 0.5f);
        Inventory.Add("золото", refund, false);
        _modules.Remove(module);
        _removedCount++;
        if (!silent) ControlsHint.Notice($"Модуль удалён: возврат {refund} золота");
        Debug.Log($"[HideoutModules] модуль удалён: возврат {refund} золота");
        return true;
    }

    /// <summary>Тик достройки модулей (вызывается периодически): completed=true когда время вышло.</summary>
    public static void Tick()
    {
        foreach (var m in _modules)
            if (!m.completed && Time.time >= m.builtAt + m.buildTime)
            {
                m.completed = true;
                var (name, _, _, _, effect) = ModuleInfo(m.kind);
                Debug.Log($"[HideoutModules] {name} достроен: эффект — {effect}");
            }
    }

    /// <summary>Отладка: форсировать достройку всех модулей (для тестов).</summary>
    public static void DebugForceCompleteAll()
    {
        foreach (var m in _modules) m.completed = true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _modules.Clear();
        _builtCount = 0;
        _removedCount = 0;
        Debug.Log("[HideoutModules] сброшено при новой игре");
    }

    /// <summary>M40 (HB20, T-370): снимок активных модулей (для save.json): values=[тип, количество].</summary>
    public static List<SaveStringList> SnapshotActive()
    {
        var list = new List<SaveStringList>();
        var counts = new Dictionary<ModuleKind, int>();
        foreach (var m in _modules)
        {
            if (!counts.ContainsKey(m.kind)) counts[m.kind] = 0;
            counts[m.kind]++;
        }
        foreach (var kv in counts)
            list.Add(new SaveStringList { values = new List<string> { kv.Key.ToString(), kv.Value.ToString() } });
        return list;
    }

    /// <summary>M40 (HB20, T-370): восстановление модулей из save.json.</summary>
    public static void RestoreActive(List<SaveStringList> data)
    {
        _modules.Clear();
        if (data == null) return;
        foreach (var entry in data)
        {
            if (entry == null || entry.values == null || entry.values.Count < 2) continue;
            if (!System.Enum.TryParse(entry.values[0], out ModuleKind kind)) continue;
            if (!int.TryParse(entry.values[1], out int count)) continue;
            for (int i = 0; i < count; i++)
                _modules.Add(new Module { kind = kind, builtAt = 0f, buildTime = 0f, completed = true });
        }
        Debug.Log($"[HideoutModules] восстановлено модулей: {_modules.Count}");
    }
}