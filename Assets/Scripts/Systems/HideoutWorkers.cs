using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-363 (HB19): рабочие убежища — наём дровосека/шахтёра/фермера/ремонтника,
/// производство ресурсов и ремонт по таймеру, плата и еда, увольнение.
/// API: Hire(kind), Fire(kind), WorkerCount(kind), Tick(dt), TotalWorkers().
/// Интегрируется с HideoutTiers (лимит рабочих) и HideoutModules (доход модулей).
/// </summary>
public static class HideoutWorkers
{
    public enum WorkerKind { Woodcutter, Miner, Farmer, Repairman }

    public class Worker
    {
        public WorkerKind kind;
        public float wage;        // плата в день (золото)
        public float foodPerDay; // еда в день
        public float progress;    // прогресс производства (0..1)
        public float workTime;    // время цикла работы (сек)
    }

    private static readonly List<Worker> _workers = new List<Worker>();
    private static int _hiredCount;
    private static int _firedCount;
    private static int _totalWagesPaid;
    private static int _totalFoodEaten;

    /// <summary>Сколько рабочих нанято (для самопроверки).&lt;/summary>
    public static int HiredCount => _hiredCount;
    /// <summary>Сколько рабочих уволено (для самопроверки).&lt;/summary>
    public static int FiredCount => _firedCount;
    /// <summary>Всего уплачено зарплаты (для самопроверки).&lt;/summary>
    public static int TotalWagesPaid => _totalWagesPaid;
    /// <summary>Всего съедено еды (для самопроверки).&lt;/summary>
    public static int TotalFoodEaten => _totalFoodEaten;

    /// <summary>Описание рабочего: (название, зарплата/день, еда/день, время цикла, производимый ресурс).</summary>
    public static (string name, int wage, int food, float workTime, string produces) WorkerInfo(WorkerKind kind)
    {
        switch (kind)
        {
            case WorkerKind.Woodcutter: return ("Дровосек", 10, 1, 20f, "дерево");
            case WorkerKind.Miner: return ("Шахтёр", 15, 1, 25f, "камень");
            case WorkerKind.Farmer: return ("Фермер", 8, 2, 30f, "еда");
            case WorkerKind.Repairman: return ("Ремонтник", 20, 1, 35f, "ремонт");
            default: return ("???", 0, 0, 0f, "");
        }
    }

    /// <summary>Количество рабочих данного типа.</summary>
    public static int WorkerCount(WorkerKind kind)
    {
        return _workers.FindAll(w => w.kind == kind).Count;
    }

    /// <summary>Общее количество рабочих.</summary>
    public static int TotalWorkers()
    {
        return _workers.Count;
    }

    /// <summary>
    /// Нанять рабочего: проверить лимит тира убежища, золото на зарплату; списать предоплату (3 дня), добавить рабочего.
    /// </summary>
    public static bool Hire(WorkerKind kind, bool silent = false)
    {
        var (name, wage, food, workTime, produces) = WorkerInfo(kind);
        int tier = HideoutTiers.CurrentTier;
        var (_, _, _, workerLimit) = HideoutTiers.Bonuses(tier);

        // Проверка лимита рабочих
        if (_workers.Count >= workerLimit)
        {
            if (!silent) ControlsHint.Notice($"Лимит рабочих убежища T{tier}: {workerLimit} (занято {_workers.Count})");
            return false;
        }

        // Проверка золота на предоплату (3 дня зарплаты)
        int advance = wage * 3;
        if (Inventory.Get("золото") < advance)
        {
            if (!silent) ControlsHint.Notice($"Не хватает золота на предоплату {name}: нужно {advance}, есть {Inventory.Get("золото")}");
            return false;
        }

        Inventory.Remove("золото", advance);
        _workers.Add(new Worker
        {
            kind = kind,
            wage = wage,
            foodPerDay = food,
            progress = 0f,
            workTime = workTime
        });
        _hiredCount++;
        _totalWagesPaid += advance;
        if (!silent) ControlsHint.Notice($"{name} нанят: зарплата {wage}/день, еда {food}/день, предоплата {advance} золота");
        Debug.Log($"[HideoutWorkers] {name} нанят: зарплата {wage}, еда {food}, время цикла {workTime:0} с");
        return true;
    }

    /// <summary>Уволить рабочего данного типа: вернуть 50% предоплаты, удалить одного рабочего.</summary>
    public static bool Fire(WorkerKind kind, bool silent = false)
    {
        var worker = _workers.Find(w => w.kind == kind);
        if (worker == null)
        {
            if (!silent) ControlsHint.Notice("Рабочий не найден");
            return false;
        }

        var (_, wage, _, _, _) = WorkerInfo(kind);
        int refund = Mathf.RoundToInt(wage * 3 * 0.5f);
        Inventory.Add("золото", refund, false);
        _workers.Remove(worker);
        _firedCount++;
        if (!silent) ControlsHint.Notice("Рабочий уволен, возврат 50% предоплаты");
        Debug.Log($"[HideoutWorkers] рабочий уволен: возврат {refund} золота");
        return true;
    }

    /// <summary>
    /// Тик производства: каждый рабочий накапливает прогресс; при завершении цикла производит ресурс
    /// (дерево/камень/еда) и потребляет еду (если нет — производительность падает).
    /// Вызывается периодически (например, раз в секунду).
    /// </summary>
    public static void Tick(float deltaTime)
    {
        foreach (var w in _workers)
        {
            // Потребление еды: 1 порция в день (упрощённо — deltaTime/86400 порций за тик)
            float foodPortions = w.foodPerDay * deltaTime / 86400f;
            int foodAvailable = Inventory.Get("еда");
            if (foodAvailable >= (int)foodPortions)
            {
                // Еда есть — производительность нормальная
            }
            else
            {
                // Еды нет — производительность падает вдвое
                w.progress += deltaTime / (w.workTime * 2f);
            }

            if (w.progress >= 1f)
            {
                w.progress = 0f;
                ProduceResource(w.kind);
            }
            else
            {
                w.progress += deltaTime / w.workTime;
            }
        }
    }

    private static void ProduceResource(WorkerKind kind)
    {
        var (name, _, _, _, produces) = WorkerInfo(kind);
        switch (kind)
        {
            case WorkerKind.Woodcutter:
                Inventory.Add("дерево", 2, false);
                Debug.Log($"[HideoutWorkers] {name} произвёл: дерево ×2");
                break;
            case WorkerKind.Miner:
                Inventory.Add("камень", 1, false);
                Debug.Log($"[HideoutWorkers] {name} произвёл: камень ×1");
                break;
            case WorkerKind.Farmer:
                Inventory.Add("еда", 3, false);
                _totalFoodEaten += 3;
                Debug.Log($"[HideoutWorkers] {name} произвёл: еда ×3");
                break;
            case WorkerKind.Repairman:
                // Ремонтник не производит ресурс, а чинит убежище (упрощённо — лог)
                Debug.Log($"[HideoutWorkers] {name} отремонтировал убежище");
                break;
        }
    }

    /// <summary>Ежедневная плата: списывает зарплату и еду у всех рабочих (вызывается раз в игровой день).</summary>
    public static void PayDailyWages(bool silent = false)
    {
        int totalWage = 0;
        int totalFood = 0;
        foreach (var w in _workers)
        {
            totalWage += (int)w.wage;
            totalFood += (int)w.foodPerDay;
        }

        if (totalWage > 0)
        {
            int gold = Inventory.Get("золото");
            if (gold >= totalWage)
            {
                Inventory.Remove("золото", totalWage);
                _totalWagesPaid += totalWage;
            }
            else
            {
                if (!silent) ControlsHint.Notice($"Не хватает золота на зарплату: нужно {totalWage}, есть {gold}");
            }
        }

        if (totalFood > 0)
        {
            int food = Inventory.Get("еда");
            if (food >= totalFood)
            {
                Inventory.Remove("еда", totalFood);
                _totalFoodEaten += totalFood;
            }
        }
    }

    /// <summary>Сброс при новой игре.&lt;/summary&gt;
    public static void ResetForNewGame()
    {
        _workers.Clear();
        _hiredCount = 0;
        _firedCount = 0;
        _totalWagesPaid = 0;
        _totalFoodEaten = 0;
        Debug.Log("[HideoutWorkers] сброшено при новой игре");
    }

    /// <summary>M40 (HB20, T-370): снимок активных рабочих (для save.json): values=[тип, количество].</summary&gt;
    public static List<SaveStringList> SnapshotActive()
    {
        var list = new List<SaveStringList>();
        var counts = new Dictionary<WorkerKind, int>();
        foreach (var w in _workers)
        {
            if (!counts.ContainsKey(w.kind)) counts[w.kind] = 0;
            counts[w.kind]++;
        }
        foreach (var kv in counts)
            list.Add(new SaveStringList { values = new List<string> { kv.Key.ToString(), kv.Value.ToString() } });
        return list;
    }

    /// <summary>M40 (HB20, T-370): восстановление рабочих из save.json.</summary&gt;
    public static void RestoreActive(List<SaveStringList> data)
    {
        _workers.Clear();
        if (data == null) return;
        foreach (var entry in data)
        {
            if (entry == null || entry.values == null || entry.values.Count < 2) continue;
            if (!System.Enum.TryParse(entry.values[0], out WorkerKind kind)) continue;
            if (!int.TryParse(entry.values[1], out int count)) continue;
            var (_, wage, food, workTime, _) = WorkerInfo(kind);
            for (int i = 0; i < count; i++)
                _workers.Add(new Worker { kind = kind, wage = wage, foodPerDay = food, progress = 0f, workTime = workTime });
        }
        Debug.Log($"[HideoutWorkers] восстановлено рабочих: {_workers.Count}");
    }
}