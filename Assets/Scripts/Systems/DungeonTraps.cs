using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-379 (HB22): ловушки подземелий — шипы, огонь, ядовитый газ в комнатах;
/// срабатывание, обнаружение/обезвреживание, урон.
/// API: SpawnTrap(pos, kind), TriggerTrap(trap), DisarmTrap(trap), ActiveTraps(), TrapCount().
/// Интегрируется с DungeonFloors (T-372), DungeonModifiers (T-373: модификатор Traps усиливает урон).
/// </summary>
public static class DungeonTraps
{
    public enum TrapKind { Spikes, Fire, PoisonGas }

    public class Trap
    {
        public int id;
        public TrapKind kind;
        public Vector3 pos;
        public bool disarmed;
        public bool triggered;
        public float damage;
        public GameObject visual;
    }

    private static readonly List<Trap> _traps = new List<Trap>();
    private static int _nextId = 1;
    private static int _trapsSpawned;
    private static int _trapsTriggered;
    private static int _trapsDisarmed;
    private static int _totalTrapDamage;

    /// <summary>Сколько ловушек порождено (для самопроверки).&lt;/summary&gt;
    public static int TrapsSpawned => _trapsSpawned;
    /// <summary>Сколько ловушек сработало (для самопроверки).&lt;/summary&gt;
    public static int TrapsTriggered => _trapsTriggered;
    /// <summary>Сколько ловушек обезврежено (для самопроверки).&lt;/summary&gt;
    public static int TrapsDisarmed => _trapsDisarmed;
    /// <summary>Всего урона от ловушек (для самопроверки).&lt;/summary&gt;
    public static int TotalTrapDamage => _totalTrapDamage;

    /// <summary>Активные (не обезвреженные и не сработавшие) ловушки.&lt;/summary&gt;
    public static List<Trap> ActiveTraps() => _traps.FindAll(t => !t.disarmed && !t.triggered);
    /// <summary>Количество активных ловушек.&lt;/summary&gt;
    public static int TrapCount() => ActiveTraps().Count;

    /// <summary>Описание ловушки: (название, урон, цвет).&lt;/summary&gt;
    public static (string name, float damage, Color color) TrapInfo(TrapKind kind)
    {
        switch (kind)
        {
            case TrapKind.Spikes: return ("Шипы", 15f, new Color(0.5f, 0.5f, 0.5f));
            case TrapKind.Fire: return ("Огонь", 20f, new Color(0.9f, 0.4f, 0.1f));
            case TrapKind.PoisonGas: return ("Ядовитый газ", 10f, new Color(0.3f, 0.8f, 0.3f));
            default: return ("???", 0f, Color.gray);
        }
    }

    /// <summary>Породить ловушку в точке: тип, урон (модификатор Traps ×2), визуал (куб).</summary&gt;
    public static Trap SpawnTrap(Vector3 pos, TrapKind kind, bool silent = false)
    {
        var (name, baseDamage, color) = TrapInfo(kind);

        // Модификатор Traps усиливает урон ×2
        float damage = baseDamage;
        if (DungeonModifiers.HasModifier(DungeonModifiers.ModifierKind.Traps))
            damage *= DungeonModifiers.ModifierMultiplier(DungeonModifiers.ModifierKind.Traps);

        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = $"DungeonTrap_{_nextId}";
        go.transform.position = pos + Vector3.up * 0.1f;
        go.transform.localScale = new Vector3(1f, 0.2f, 1f);

        var renderer = go.GetComponent<Renderer>();
        if (renderer != null) renderer.material.color = color;

        var trap = new Trap
        {
            id = _nextId++,
            kind = kind,
            pos = pos,
            disarmed = false,
            triggered = false,
            damage = damage,
            visual = go
        };
        _traps.Add(trap);
        _trapsSpawned++;

        if (!silent) Debug.Log($"[DungeonTraps] ловушка #{trap.id} ({name}, урон {damage:0}) порождена в {pos}");
        return trap;
    }

    /// <summary>Сработала ловушка: нанести урон игроку, пометить triggered.&lt;/summary&gt;
    public static void TriggerTrap(int trapId, bool silent = false)
    {
        var trap = _traps.Find(t => t.id == trapId);
        if (trap == null || trap.disarmed || trap.triggered) return;

        trap.triggered = true;
        _trapsTriggered++;
        _totalTrapDamage += (int)trap.damage;

        // Нанести урон игроку
        var player = GameObject.Find("Player");
        if (player != null)
        {
            var combat = player.GetComponent<SwordCombat>();
            if (combat != null) combat.TakeDamage(trap.damage);
        }

        var (name, _, _) = TrapInfo(trap.kind);
        if (!silent) ControlsHint.Notice($"Ловушка сработала: {name}, урон {trap.damage:0}");
        Debug.Log($"[DungeonTraps] ловушка #{trap.id} ({name}) сработала: урон {trap.damage:0}");

        // Визуал: скрыть после срабатывания
        if (trap.visual != null) trap.visual.SetActive(false);
    }

    /// <summary>Обезвредить ловушку: пометить disarmed, вернуть 5 золота (бонус за осторожность).&lt;/summary&gt;
    public static bool DisarmTrap(int trapId, bool silent = false)
    {
        var trap = _traps.Find(t => t.id == trapId);
        if (trap == null || trap.disarmed || trap.triggered)
        {
            if (!silent) ControlsHint.Notice("Ловушка уже неактивна");
            return false;
        }

        trap.disarmed = true;
        _trapsDisarmed++;
        Inventory.Add("золото", 5, false);

        var (name, _, _) = TrapInfo(trap.kind);
        if (!silent) ControlsHint.Notice($"Ловушка обезврежена: {name}, бонус +5 золота");
        Debug.Log($"[DungeonTraps] ловушка #{trap.id} ({name}) обезврежена");

        // Визуал: затемнить
        if (trap.visual != null)
        {
            var renderer = trap.visual.GetComponent<Renderer>();
            if (renderer != null) renderer.material.color = Color.gray * 0.3f;
        }
        return true;
    }

    /// <summary>Тик: проверять срабатывание ловушек при приближении игрока (радиус 1 м).&lt;/summary&gt;
    public static void TickTraps(float playerRadius = 1f)
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        foreach (var trap in _traps)
        {
            if (trap.disarmed || trap.triggered) continue;

            float dist = Vector3.Distance(player.transform.position, trap.pos);
            if (dist <= playerRadius)
                TriggerTrap(trap.id, silent: false);
        }
    }

    /// <summary>Сброс при новой игре.&lt;/summary&gt;
    public static void ResetForNewGame()
    {
        foreach (var t in _traps)
            if (t.visual != null) Object.Destroy(t.visual);
        _traps.Clear();
        _nextId = 1;
        _trapsSpawned = 0;
        _trapsTriggered = 0;
        _trapsDisarmed = 0;
        _totalTrapDamage = 0;
        Debug.Log("[DungeonTraps] сброшено при новой игре");
    }
}