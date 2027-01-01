using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-032: память фракций о поступках (Dwarf Fortress). Фракции уже помнят через
/// репутацию (убийство −3, враждебность ≤ −25, цены). T-032 добавляет ответные
/// отряды: если репутация с фракцией F ≤ −25 (враждебна), раз в ~3 минуты F посылает
/// отряд мстителей (3 бойца) к герою. Отряд охотится на героя (SetHostile(true)),
/// без «дома» — преследует. Уведомление + журнал фракций + лента мировых событий.
/// </summary>
public static class FactionVengeance
{
    private static readonly Dictionary<Faction, float> _lastRetaliation = new Dictionary<Faction, float>();
    private const float RetaliationInterval = 300f; // M43: отряд мстителей раз в 5 минут на фракцию (было 3)
    private const int SquadSize = 3;

    /// <summary>Число отправленных отрядов мстителей (для тестов).</summary>
    public static int RetaliationCount { get; private set; }

    /// <summary>Вызывается каждый кадр из FactionVengeanceDriver.</summary>
    public static void Tick()
    {
        foreach (Faction f in System.Enum.GetValues(typeof(Faction)))
        {
            if (f == Faction.Neutral) continue;
            if (!Reputation.IsHostile(f)) continue;

            float last;
            _lastRetaliation.TryGetValue(f, out last);
            if (Time.time - last < RetaliationInterval) continue;

            SendRetaliationSquad(f);
            _lastRetaliation[f] = Time.time;
        }
    }

    /// <summary>Отправить отряд мстителей фракции F к герою (3 бойца в 40–70 м).</summary>
    public static void SendRetaliationSquad(Faction f)
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        var wg = WorldGenerator.Instance;
        Vector3 heroPos = player.transform.position;

        for (int i = 0; i < SquadSize; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(40f, 70f);
            Vector3 pos = heroPos + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
            if (wg != null) pos.y = wg.GetHeight(pos.x, pos.z);

            var go = new GameObject("VengeanceBandit");
            go.transform.position = pos;
            Bandit.ForceNextFaction(f);
            Bandit.ForceNextLevel(3);
            var bandit = go.AddComponent<Bandit>();
            bandit.SetHostile(true); // отряд мстителей охотится на героя
        }

        RetaliationCount++;
        string fname = Factions.Russian(f);
        ControlsHint.Notice($"Отряд мстителей: {fname} посылает отряд за героем!");
        FactionJournal.Log($"{fname}: отправлен отряд мстителей (репутация {Reputation.Get(f)})");
        WorldEventFeed.Report($"Отряд мстителей фракции «{fname}» ({SquadSize} бойцов)", 2, heroPos);
        StoryTeller.ReportNews($"Фракция «{fname}» посылает отряд мстителей");
        Debug.Log($"[FactionVengeance] отряд мстителей: {fname}, репутация {Reputation.Get(f)}, всего отрядов {RetaliationCount}");
    }

    /// <summary>T-032: форсировать отряд мстителей (для теста -vengeancetest).</summary>
    public static void ForceRetaliation(Faction f) => SendRetaliationSquad(f);

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _lastRetaliation.Clear();
        RetaliationCount = 0;
    }
}

/// <summary>Драйвер отрядов мстителей.</summary>
public class FactionVengeanceDriver : MonoBehaviour
{
    private void Update() => FactionVengeance.Tick();
}