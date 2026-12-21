using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-008: Осада лагеря — штурм укреплённого лагеря.
/// Ворота у каждого лагеря: герой бьёт по ним (E в 4 м) — 5 ударов (раз в 1 с),
/// ворота падают, лагерь деморализуется (как при смерти главаря B-20).
/// Лестница: F в 3 м от частокола — перелезть (2 с, кулдаун 5 с).
/// Вышка: F рядом с лагерем — забраться на 10 с.
/// </summary>
public static class CampSiege
{
    /// <summary>Ворота одного лагеря.</summary>
    private class GateEntry
    {
        public BanditCamp camp;
        public GameObject gate;
        public float hp = 100f;
        public int hits;
        public float lastHit;
    }

    private const float GateMaxHP = 100f;
    private const int GateHitsToBreach = 5;       // ударов тарана до падения
    private const float HitCooldown = 1f;         // с между ударами

    private static readonly List<GateEntry> _gates = new List<GateEntry>();

    // === Лестница ===
    private static bool _climbingFence;
    private static float _climbFenceEnd;
    private static float _climbFenceCooldown;

    // === Вышка ===
    private static bool _onWatchtower;
    private static float _watchtowerEnd;
    private static float _watchtowerCooldown;

    /// <summary>Инициализация: вызывается из BanditCamp.BuildGate для каждого лагеря.</summary>
    public static void RegisterGate(BanditCamp camp, GameObject gate)
    {
        if (gate == null) return;
        _gates.Add(new GateEntry { camp = camp, gate = gate });
    }

    /// <summary>Сброс при уничтожении лагеря (полная зачистка).</summary>
    public static void UnregisterGate(BanditCamp camp)
    {
        _gates.RemoveAll(g => g.camp == camp);
    }

    /// <summary>HP ближайших в 4 м ворот (для теста; 0 — ворот рядом нет).</summary>
    public static float NearestGateHP(Vector3 heroPos)
    {
        GateEntry g = FindNearGate(heroPos);
        return g != null ? g.hp : 0f;
    }

    /// <summary>Есть ли рядом с героем ворота (в 4 м).</summary>
    public static bool HasGateNear(Vector3 heroPos) => FindNearGate(heroPos) != null;

    /// <summary>Позиция ближайших ворот (Vector3.zero — ворот нет; для теста).</summary>
    public static Vector3 NearestGatePos(Vector3 heroPos)
    {
        GateEntry g = FindNearGate(heroPos);
        return g != null ? g.gate.transform.position : Vector3.zero;
    }

    /// <summary>Позиция ВСЕХ ворот (для теста: телепорт героя к первым воротам).</summary>
    public static Vector3 FirstGatePos => _gates.Count > 0 ? _gates[0].gate.transform.position : Vector3.zero;

    private static GateEntry FindNearGate(Vector3 heroPos)
    {
        GateEntry best = null;
        float bestDist = 4f;
        foreach (var g in _gates)
        {
            if (g.gate == null) continue;
            float d = Vector3.Distance(heroPos, g.gate.transform.position);
            if (d <= bestDist) { bestDist = d; best = g; }
        }
        return best;
    }

    /// <summary>
    /// T-008: попытка таранить ворота — E в 4 м от ворот.
    /// 5 ударов (каждый 1 с) — ворота падают, лагерь деморализуется.
    /// Возвращает true, если ворота пали этим ударом.
    /// </summary>
    public static bool TryRamGate(Vector3 heroPos)
    {
        GateEntry g = FindNearGate(heroPos);
        if (g == null) return false;

        // Кулдаун 1 с между ударами
        if (Time.time - g.lastHit < HitCooldown) return false;

        g.lastHit = Time.time;
        g.hits++;
        g.hp = GateMaxHP * (1f - (float)g.hits / GateHitsToBreach);

        GameAudio.PlayAt(g.gate.transform.position, GameAudio.Hit, 0.7f, 1.2f);
        ControlsHint.Notice($"Таран ворота: удар {g.hits}/{GateHitsToBreach}");

        if (g.hits >= GateHitsToBreach)
        {
            BreachGate(g);
            return true;
        }
        return false;
    }

    /// <summary>Ворота пали — лагерь деморализуется (аналог B-20), объект ворот уничтожен.</summary>
    private static void BreachGate(GateEntry g)
    {
        Debug.Log($"[T-008] ворота пали: лагерь {Factions.Russian(g.camp.Faction)} ({g.camp.Center.x:0},{g.camp.Center.z:0}) деморализован");
        ControlsHint.Notice("Ворота пали! Лагерь деморализован");

        BanditCamp.DemoralizeCampAt(g.camp.Center);

        GameAudio.PlayAt(g.gate.transform.position, GameAudio.Hit, 0.8f, 1.0f);
        Object.Destroy(g.gate);
        _gates.Remove(g);
    }

    /// <summary>Сколько всего ворот сейчас стоит (для DIAG/тестов).</summary>
    public static int GateCount => _gates.Count;

    /// <summary>Лезет ли герой через частокол.</summary>
    public static bool IsClimbingFence => _climbingFence;

    /// <summary>На вышке ли герой.</summary>
    public static bool IsOnWatchtower => _onWatchtower;

    /// <summary>
    /// T-008: попытка лезть через частокол — F в 3 м от частокола.
    /// 2 с лезет, потом кулдаун 5 с.
    /// </summary>
    public static bool TryClimbFence(Vector3 heroPos)
    {
        if (_climbingFence) return false;
        if (Time.time < _climbFenceCooldown) return false;

        // Частокол — кольцо кольев радиусом 6.5 м вокруг центра лагеря
        foreach (var camp in BanditCamp.Camps)
        {
            Vector3 flat = heroPos - camp.center;
            flat.y = 0f;
            float distToCenter = flat.magnitude;
            float distToFence = Mathf.Abs(distToCenter - 6.5f);
            if (distToFence > 3f) continue;

            _climbingFence = true;
            _climbFenceEnd = Time.time + 2f;
            _climbFenceCooldown = Time.time + 7f; // 2 с лезания + 5 с кулдаун
            Debug.Log($"[T-008] лезет через частокол лагеря {Factions.Russian(camp.faction)}");
            ControlsHint.Notice("Лезет через частокол...");
            return true;
        }
        return false;
    }

    /// <summary>Проверка окончания лезания — вызывается каждый кадр.</summary>
    public static void TickClimb()
    {
        if (_climbingFence && Time.time >= _climbFenceEnd)
        {
            _climbingFence = false;
            Debug.Log("[T-008] слез с частокола");
        }
    }

    /// <summary>
    /// T-008: попытка забраться на вышку — F рядом с лагерем (в 8 м от центра).
    /// 10 с на вышке, потом кулдаун 5 с.
    /// </summary>
    public static bool TryClimbWatchtower(Vector3 heroPos)
    {
        if (_onWatchtower) return false;
        if (Time.time < _watchtowerCooldown) return false;

        foreach (var camp in BanditCamp.Camps)
        {
            Vector3 flat = heroPos - camp.center;
            flat.y = 0f;
            if (flat.magnitude > 8f) continue;

            _onWatchtower = true;
            _watchtowerEnd = Time.time + 10f;
            _watchtowerCooldown = Time.time + 15f;
            Debug.Log($"[T-008] забрался на вышку лагеря {Factions.Russian(camp.faction)} на 10 с");
            ControlsHint.Notice("На вышке!");
            return true;
        }
        return false;
    }

    /// <summary>Проверка окончания времени на вышке — вызывается каждый кадр.</summary>
    public static void TickWatchtower()
    {
        if (_onWatchtower && Time.time >= _watchtowerEnd)
        {
            _onWatchtower = false;
            Debug.Log("[T-008] слез с вышки");
        }
    }
}