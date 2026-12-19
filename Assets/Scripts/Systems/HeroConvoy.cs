using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-005: временный конвой для перехода героя — у городов и стоянок (кнопка в меню
/// торговца; у стоянки CaravanStop есть торговец) можно нанять 2–3 бойцов уровня 3–7
/// за 150 золота. Конвой следует за героем и прикрывает его от врагов; распускается
/// при прибытии в город, при потере всех бойцов или через 240 с.
/// </summary>
public static class HeroConvoy
{
    public const int Cost = 150;
    private const float TimeoutSec = 240f;   // «один переход» с запасом
    private const float ArrivalRadius = 25f; // прибытие в город

    private static readonly List<Bandit> _convoy = new List<Bandit>();
    private static float _hiredAt = -1f;
    private static HeroConvoyMonitor _monitor;

    /// <summary>Бойцы конвоя (включая мёртвых до очистки; для расталкивания и DIAG).</summary>
    public static IReadOnlyList<Bandit> Convoy => _convoy;

    /// <summary>Количество живых бойцов конвоя.</summary>
    public static int ActiveCount
    {
        get
        {
            int n = 0;
            foreach (var b in _convoy) if (b != null && !b.IsDead) n++;
            return n;
        }
    }

    /// <summary>
    /// T-005: нанять конвой перехода. false — уже есть конвой, не хватает золота или нет игрока.
    /// </summary>
    public static bool TryHire()
    {
        if (ActiveCount > 0)
        {
            ControlsHint.Notice("Конвой уже сопровождает вас");
            return false;
        }

        var player = GameObject.Find("Player");
        if (player == null) return false;

        int gold = Inventory.Get("золото");
        if (gold < Cost)
        {
            ControlsHint.Notice($"Не хватает золота: нужно {Cost}, есть {gold}");
            return false;
        }

        Inventory.Remove("золото", Cost);

        // Спавн: 2–3 бандита уровня 3–7 вокруг героя (по кругу, как охрана каравана B-27)
        int count = Random.Range(2, 4);
        Vector3 basePos = player.transform.position;
        for (int i = 0; i < count; i++)
        {
            float angle = i / (float)count * Mathf.PI * 2f;
            Vector3 pos = basePos + new Vector3(Mathf.Cos(angle) * 3.5f, 0f, Mathf.Sin(angle) * 3.5f);

            var go = new GameObject("HeroEscort");
            go.transform.position = pos;
            Bandit.ForceNextFaction(Faction.Dustmen);
            Bandit.ForceNextLevel(Random.Range(3, 8));
            var bandit = go.AddComponent<Bandit>();
            bandit.SetHeroEscort(true);
            _convoy.Add(bandit);
            Debug.Log($"[HeroConvoy] боец нанят: уровень {bandit.Level}");
        }

        _hiredAt = Time.time;
        EnsureMonitor();

        ControlsHint.Notice($"Конвой нанят: {_convoy.Count} бойцов за {Cost} золота — сопровождает вас на переход");
        Debug.Log($"[HeroConvoy] конвой нанят: {_convoy.Count} бойцов, -{Cost} золота");
        return true;
    }

    /// <summary>T-005: распустить конвой (бойцы возвращаются к обычному нейтральному AI).</summary>
    public static void Disband(string reason)
    {
        if (_convoy.Count == 0) return;

        int n = 0;
        foreach (var b in _convoy)
        {
            if (b == null || b.IsDead) continue;
            b.SetHeroEscort(false);
            n++;
        }
        _convoy.Clear();
        _hiredAt = -1f;

        if (n > 0) ControlsHint.Notice(reason);
        Debug.Log($"[HeroConvoy] конвой распущен ({n} бойцов): {reason}");
    }

    private static void EnsureMonitor()
    {
        if (_monitor != null) return;
        var go = new GameObject("HeroConvoyMonitor");
        _monitor = go.AddComponent<HeroConvoyMonitor>();
    }

    /// <summary>T-005: проверка распада конвоя — вызывается монитором каждый кадр.</summary>
    public static void TickMonitor()
    {
        if (_convoy.Count == 0) return;

        // Все бойцы мертвы — конвой потерян
        bool anyAlive = false;
        foreach (var b in _convoy) if (b != null && !b.IsDead) { anyAlive = true; break; }
        if (!anyAlive) { Disband("Конвой потерян"); return; }

        // Прибытие в город — переход окончен
        var player = GameObject.Find("Player");
        if (player != null)
        {
            foreach (var city in Cities.All)
            {
                if (Vector3.Distance(player.transform.position, city.Center) <= ArrivalRadius)
                {
                    Disband($"Прибытие в город {city.Name}: конвой распущен");
                    return;
                }
            }
        }

        // Тайм-аут «перехода»
        if (_hiredAt >= 0f && Time.time - _hiredAt >= TimeoutSec)
            Disband("Время конвоя истекло");
    }
}

/// <summary>
/// T-005: монитор конвоя — распад при прибытии в город, потере бойцов или тайм-ауте.
/// </summary>
public class HeroConvoyMonitor : MonoBehaviour
{
    private void Update() => HeroConvoy.TickMonitor();
}
