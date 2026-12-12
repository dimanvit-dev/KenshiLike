using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B-3: нейтральные караваны в духе Kenshi — группы из 2-3 нейтралов, бродящие
/// между лагерями по маршруту (лагерь A → лагерь B → обратно). Не атакуют игрока;
/// у лидера висит Trader: F рядом открывает меню торговли прямо в пути.
/// </summary>
public class Caravan : MonoBehaviour
{
    private class Group
    {
        public readonly List<Bandit> members = new List<Bandit>();
        public readonly List<Vector3> route = new List<Vector3>();
        public int leg;
    }

    private static readonly List<Group> _groups = new List<Group>();
    private float _timer;

    /// <summary>
    /// Заспавнить караваны. Маршруты прокладываются между городами (если они построены),
    /// иначе между лагерями — так караваны ходят по «обжитым» землям.
    /// </summary>
    public static void SpawnAll(int count = 3)
    {
        var camps = BanditCamp.Camps;

        // Точки маршрутов: сначала города, если их нет — лагеря
        var nodes = new List<Vector3>();
        foreach (var city in Cities.All) nodes.Add(city.Center);
        if (nodes.Count < 2)
            foreach (var camp in camps) nodes.Add(camp.center);
        if (nodes.Count < 2) return;

        var go = new GameObject("Caravans");
        go.AddComponent<Caravan>();

        for (int c = 0; c < count; c++)
        {
            int a = Random.Range(0, nodes.Count);
            int b = (a + 1 + Random.Range(0, nodes.Count - 1)) % nodes.Count;
            if (a == b) continue;

            var group = new Group();
            group.route.Add(nodes[a]);
            group.route.Add(nodes[b]);

            int size = Random.Range(2, 4);
            for (int i = 0; i < size; i++)
            {
                // старт — у ворот города/лагеря, с разбросом
                Vector3 start = nodes[a];
                start.x += Random.Range(-3f, 3f);
                start.z += Random.Range(-3f, 3f);

                var ngo = new GameObject(i == 0 ? "CaravanLeader" : "CaravanMember");
                ngo.transform.position = start;
                Bandit.ForceNextFaction(Faction.Neutral);
                var bandit = ngo.AddComponent<Bandit>();
                bandit.SetHostile(false);
                bandit.SetForcedTarget(nodes[b]);
                group.members.Add(bandit);

                // Лидер — ходячий торговец: F открывает меню в пути
                if (i == 0)
                {
                    var trader = ngo.AddComponent<Trader>();
                    trader.SetMobile();
                    trader.Init(Trader.TraderType.General, Faction.Neutral);
                }
            }
            _groups.Add(group);
        }
        Debug.Log($"[Caravan] караванов заспавнено: {_groups.Count} (маршруты: {(Cities.All.Count >= 2 ? "города" : "лагеря")})");
    }

    private void Update()
    {
        _timer -= Time.deltaTime;
        if (_timer > 0f) return;
        _timer = 1f;

        foreach (var group in _groups)
        {
            // Убираем уничтоженных участников (убиты или выгружены вместе с чанком):
            // обращение к transform у destroyed-объекта даёт NullReferenceException
            group.members.RemoveAll(m => m == null);

            if (group.members.Count == 0 || group.route.Count < 2) continue;

            // Если половина группы у WAYPOINT-а — переходим на следующий этап маршрута
            Vector3 wp = group.route[group.leg % group.route.Count];
            int arrived = 0;
            foreach (var m in group.members)
                if (!m.IsDead && Vector3.Distance(m.transform.position, wp) < 4f) arrived++;
            if (arrived >= Mathf.CeilToInt(group.members.Count * 0.5f))
                group.leg = (group.leg + 1) % group.route.Count;

            wp = group.route[group.leg % group.route.Count];
            foreach (var m in group.members)
                if (!m.IsDead) m.SetForcedTarget(wp);
        }
    }
}