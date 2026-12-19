using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-007: союзные подкрепления при осаде — при репутации фракции ≥ 25 и враждебности
/// к врагу осады, фракция присылает подкрепление (2–3 бойца уровня 4–7) помогать герою
/// при штурме лагеря или защите города. Кулдаун на фракцию 180 с.
/// </summary>
public static class AlliedReinforcements
{
    private const int RepThreshold = 25;
    private const float CooldownSec = 180f;

    private static readonly Dictionary<Faction, float> _lastSent = new Dictionary<Faction, float>();
    private static int _totalSent;

    /// <summary>Всего отправлено подкреплений за сессию (для DIAG/тестов).</summary>
    public static int TotalSent => _totalSent;

    /// <summary>
    /// T-007: уведомление об осаде — enemyFaction враг, у которого бьются; allied может прислать подкрепление.
    /// </summary>
    public static void NotifySiege(Faction enemyFaction, Vector3 heroPos)
    {
        if (enemyFaction == Faction.Neutral) return; // нейтралов не атакуют по фракционной вражде

        foreach (var f in new[] { Faction.Dustmen, Faction.Shek, Faction.Hivers })
        {
            if (f == enemyFaction) continue; // своя фракция не помогает против себя
            if (Reputation.Get(f) < RepThreshold) continue; // фракция не союзная
            if (!FactionRelations.AreHostile(f, enemyFaction)) continue; // фракция не враждебна врагу осады

            // Кулдаун на фракцию: first call (last=0) проходит, повторные в течение 180 с — нет
            float last;
            _lastSent.TryGetValue(f, out last);
            if (last > 0f && Time.time - last < CooldownSec) continue; // кулдаун active
            _lastSent[f] = Time.time;

            SendReinforcements(f, enemyFaction, heroPos);
        }
    }

    private static void SendReinforcements(Faction allyFaction, Faction enemyFaction, Vector3 heroPos)
    {
        var wg = UnityEngine.Object.FindObjectOfType<WorldGenerator>();
        if (wg == null) return;

        int count = Random.Range(2, 4); // 2–3 бойца
        int sent = 0;
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float radius = Random.Range(15f, 25f);
            float x = heroPos.x + Mathf.Cos(angle) * radius;
            float z = heroPos.z + Mathf.Sin(angle) * radius;

            var go = new GameObject("AllyReinforcement");
            go.transform.position = new Vector3(x, wg.GetHeight(x, z), z);
            Bandit.ForceNextFaction(allyFaction);
            Bandit.ForceNextLevel(Random.Range(4, 8));
            var bandit = go.AddComponent<Bandit>();
            bandit.SetHostile(true); // враждебны врагу осады (через фракционную вражду f vs enemy)
            bandit.SetWild(true); // выгрузка вдали как у «диких» (M25)
            bandit.SetHome(heroPos, 30f); // держатся района боя
            sent++;
        }

        _totalSent += sent;
        Debug.Log($"[T-007] подкрепление фракции {Factions.Russian(allyFaction)}: {sent} бойцов против {Factions.Russian(enemyFaction)} (репутация {Reputation.Get(allyFaction)})");
        ControlsHint.Notice($"Подкрепление фракции {Factions.Russian(allyFaction)} приходит на помощь!");
    }
}
