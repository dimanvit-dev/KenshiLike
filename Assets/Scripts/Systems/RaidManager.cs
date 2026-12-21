using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B-16: отряд налёта. Живёт списком в RaidManager; бойцы (Bandit) читают
/// Anchor и Goal каждый кадр, поэтому отряд идёт кучно без лишних запросов к сцене.
/// </summary>
public class RaidSquad
{
    public readonly List<Bandit> Members = new List<Bandit>();

    /// <summary>Точка сбора — центр масс живых бойцов (обновляется каждый кадр).</summary>
    public Vector3 Anchor;

    /// <summary>Куда идёт отряд: ближайший враг у цели налёта либо свой лагерь.</summary>
    public Vector3 Goal;
}

/// <summary>
/// B-16: налёты лагерей. Лагерь 2-го тира и выше раз в 4–7 минут отправляет отряд из 3–4
/// собственных бойцов к лагерю враждебной фракции (если таких нет — к чужому патрулю).
/// Отряд идёт кучно (радиус 6 м), у цели дерётся обычным ИИ Bandit, победители возвращаются
/// домой. Бойцы не спавнятся — население мира от налётов не растёт.
/// Никаких FindObjectsOfType: отряды и бойцы живут списками (Bandit.All), один таймер на лагерь.
/// </summary>
public class RaidManager : MonoBehaviour
{
    private class CampRaid
    {
        public BanditCamp.CampInfo camp;
        public float timer;
    }

    private class Squad
    {
        public BanditCamp.CampInfo home;
        public Faction faction;
        public Vector3 target;        // точка налёта: центр чужого лагеря или чужого патруля
        public string targetName;
        public Faction targetFaction; // B-56: фракция защищаемого лагеря/ патруля (цель налёта) — для награды за помощь героя
        public readonly RaidSquad squad = new RaidSquad();
        public int started;
        public float age;
        public bool returning;
        public bool engaged;
        public string outcome = "";
    }

    private const float RaidIntervalMin = 240f;   // 4 минуты
    private const float RaidIntervalMax = 420f;   // 7 минут
    private const int MinSquad = 3;
    private const int MaxSquad = 4;
    private const float TargetRadius = 35f;       // враги в этом радиусе от точки налёта — цели отряда
    private const float MaxRaidSeconds = 300f;    // страховка от застрявшего налёта
    private const float ReturnSeconds = 120f;
    private const float PlayerRange = 230f;       // дальше SpawnDirector убирает бойцов — налёт не разыгрываем
    private const float TickSeconds = 1f;

    private static RaidManager _instance;
    private static bool _fastTest;                // -raidtest: первый налёт через 4 с у всех лагерей
    private static bool _testMoved;
    private static bool _testLaunched;

    private readonly List<CampRaid> _camps = new List<CampRaid>();
    private readonly List<Squad> _squads = new List<Squad>();
    private Transform _player;

    /// <summary>Сколько отрядов сейчас в пути (диагностика).</summary>
    public static int ActiveRaids => _instance != null ? _instance._squads.Count : 0;

    /// <summary>B-56 (-raidhelptest): точка боя первого активного налёта; Vector3.zero — налётов нет.</summary>
    public static Vector3 FirstRaidTarget
    {
        get
        {
            if (_instance == null || _instance._squads.Count == 0) return Vector3.zero;
            return _instance._squads[0].target;
        }
    }

    public static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("RaidManager");
        _instance = go.AddComponent<RaidManager>();
        _instance.InvokeRepeating(nameof(Tick), 1f, TickSeconds);
    }

    private void Awake()
    {
        _instance = this;
        foreach (var arg in System.Environment.GetCommandLineArgs())
            // -raidhelptest (B-56) тоже ускоряет налёты: тесту нужна развязка рядом с героем
            if (arg == "-raidtest" || arg == "-raidhelptest") _fastTest = true;
    }

    private void Update()
    {
        // Точка сбора — центр масс живых бойцов: считается каждый кадр, чтобы отряд шёл кучно
        for (int i = 0; i < _squads.Count; i++)
        {
            var s = _squads[i];
            Vector3 sum = Vector3.zero;
            int n = 0;
            foreach (var m in s.squad.Members)
            {
                if (m == null || m.IsDead) continue;
                sum += m.transform.position;
                n++;
            }
            if (n > 0) s.squad.Anchor = sum / n;
        }
    }

    private void Tick()
    {
        if (MainMenu.IsOpen || ControlsHint.IsGameOver) return;

        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
        }

        SyncCamps();

        foreach (var cr in _camps)
        {
            cr.timer -= TickSeconds;
            if (cr.timer > 0f) continue;
            cr.timer = Random.Range(RaidIntervalMin, RaidIntervalMax);
            TryLaunch(cr);
        }

        for (int i = _squads.Count - 1; i >= 0; i--)
        {
            var s = _squads[i];
            s.age += TickSeconds;
            s.squad.Members.RemoveAll(m => m == null || m.IsDead);

            if (s.squad.Members.Count == 0)
            {
                // B-56: налётчики уничтожены — защищаемый лагерь выжил. Если герой был в 40 м от
                // места боя, он помог отбиться: +2 репутации фракции цели (один раз на налёт).
                bool heroHelped = _player != null && Flat(_player.position, s.target) <= 40f;
                if (heroHelped)
                {
                    Reputation.Add(s.targetFaction, 2);
                    ControlsHint.Notice("Лагерь отбился — спасибо за помощь");
                    Debug.Log($"[Raid] помощь героя засчитана: +2 репутации {Factions.Russian(s.targetFaction)}");
                }
                else
                {
                    Debug.Log($"[Raid] налёт окончен: отряд уничтожен, герой далеко — победили {Factions.Russian(s.targetFaction)} (защитный лагерь выжил)");
                }
                Debug.Log($"[Raid] отряд фракции {Factions.Russian(s.faction)}: налёт окончен — отряд уничтожен возле {s.targetName} ({s.target.x:0},{s.target.z:0})");
                _squads.RemoveAt(i);
                continue;
            }

            if (!s.returning)
            {
                // Цель отряда — ближайший к нему враждебный фракционер у точки налёта
                Vector3 goal = s.target;
                float nearest = float.MaxValue;
                bool any = false;
                foreach (var b in Bandit.All)
                {
                    if (b == null || b.IsDead || !b.Hostile) continue;
                    if (!FactionRelations.AreHostile(s.faction, b.CurrentFaction)) continue;
                    if (Flat(b.transform.position, s.target) > TargetRadius) continue;
                    any = true;
                    float d = Flat(b.transform.position, s.squad.Anchor);
                    if (d < nearest) { nearest = d; goal = b.transform.position; }
                }
                s.squad.Goal = goal;

                if (!s.engaged && any && nearest < 20f)
                {
                    s.engaged = true;
                    Debug.Log($"[Raid] отряд фракции {Factions.Russian(s.faction)} вступил в бой возле {s.targetName} ({s.squad.Anchor.x:0},{s.squad.Anchor.z:0})");
                }

                if (!any && Flat(s.squad.Anchor, s.target) < 20f)
                {
                    // Победа: у цели не осталось враждебных фракционеров
                    s.returning = true;
                    s.outcome = "победа";
                }
                else if (s.age > MaxRaidSeconds)
                {
                    s.returning = true;
                    s.outcome = "отход по времени";
                }
            }
            else
            {
                s.squad.Goal = s.home.center;
                if (Flat(s.squad.Anchor, s.home.center) < 10f || s.age > MaxRaidSeconds + ReturnSeconds)
                {
                    foreach (var m in s.squad.Members)
                        if (m != null) m.SetRaid(null);
                    // B-56: налёт окончен возвратом домой; если отряд победил — защищаемый лагерь разгромлен
                    if (s.outcome == "победа")
                        Debug.Log($"[Raid] налёт окончен: лагерь разгромлен — победили {Factions.Russian(s.faction)}");
                    Debug.Log($"[Raid] отряд фракции {Factions.Russian(s.faction)}: налёт окончен — {s.outcome}, вернулись {s.squad.Members.Count} из {s.started}");
                    _squads.RemoveAt(i);
                }
            }
        }
    }

    /// <summary>Один таймер на лагерь: лагеря 2-го тира и выше (регистрируются по мере постройки).</summary>
    private void SyncCamps()
    {
        foreach (var c in BanditCamp.Camps)
        {
            if (c.tier < 2 || c.faction == Faction.Neutral) continue;
            bool known = false;
            foreach (var cr in _camps) if (cr.camp == c) { known = true; break; }
            if (known) continue;
            _camps.Add(new CampRaid { camp = c, timer = _fastTest ? 4f : Random.Range(RaidIntervalMin, RaidIntervalMax) });
        }

        // -raidtest: учебный налёт из лагеря 1-го тира в пустую точку — проверяет путь «победа → возврат домой»
        if (_fastTest && !_testLaunched && _player != null)
        {
            foreach (var c in BanditCamp.Camps)
            {
                if (c.tier >= 2) continue;
                _testLaunched = true;
                Vector3 away = c.center - _player.position;
                away.y = 0f;
                Launch(c, c.center + away.normalized * 45f, "учебная цель", c.faction);
                break;
            }
        }
    }

    private void TryLaunch(CampRaid cr)
    {
        var home = cr.camp;

        // Цель — ближайший лагерь чужой фракции; если враждебных лагерей нет — чужой патруль
        Vector3 target = home.center;
        string targetName = "";
        Faction targetFaction = home.faction; // B-56: фракция цели (защищаемого лагеря/патруля)
        bool hasTarget = false;
        float best = float.MaxValue;
        foreach (var c in BanditCamp.Camps)
        {
            if (c.faction == home.faction) continue;
            float d = Flat(c.center, home.center);
            if (d < best)
            {
                best = d;
                target = c.center;
                targetName = $"лагерь {Factions.Russian(c.faction)}";
                targetFaction = c.faction; // B-56
                hasTarget = true;
            }
        }
        if (!hasTarget)
        {
            if (!PatrolManager.TryGetHostilePatrol(home.center, home.faction, out target, out targetFaction)) return;
            targetName = "чужой патруль";
        }

        // Налёт разыгрывается рядом с игроком: дальше бойцов убирает SpawnDirector
        if (_player == null || Flat(_player.position, target) > PlayerRange || Flat(_player.position, home.center) > PlayerRange)
        {
            cr.timer = 20f;
            return;
        }

        if (!Launch(home, target, targetName, targetFaction))
        {
            cr.timer = 45f; // лагерь поредел — попробуем позже
            return;
        }

        if (Flat(_player.position, home.center) < 150f || Flat(_player.position, target) < 150f)
            ControlsHint.Notice($"Налёт: отряд {Factions.Russian(home.faction)} идёт на {targetName}");

        // -raidtest: героя ставят в 34 м к югу от цели первого налёта — бой видно на скриншоте
        if (_fastTest && !_testMoved)
        {
            _testMoved = true;
            float px = target.x, pz = target.z - 34f;
            var wg = WorldGenerator.Instance;
            _player.position = new Vector3(px, wg != null ? wg.GetHeight(px, pz) + 1.2f : target.y + 1.2f, pz);
            Physics.SyncTransforms(); // иначе CharacterController вернёт героя в старую позу
        }
    }

    /// <summary>Собрать отряд из собственных бойцов лагеря и отправить к цели; false — бойцов не хватает.</summary>
    private bool Launch(BanditCamp.CampInfo home, Vector3 target, string targetName, Faction targetFaction)
    {
        // Отряд — собственные бойцы лагеря (население не растёт): без главаря, занятых
        // караваном/постом и уже ушедших в налёт
        var candidates = new List<Bandit>();
        foreach (var b in Bandit.All)
        {
            if (b == null || b.IsDead || !b.Hostile || b.CurrentFaction != home.faction) continue;
            if (b.IsBoss || b.IsRaider || b.HasForcedTarget || b.IsCompanion) continue;
            if ((b.Home - home.center).magnitude > 16f) continue;
            candidates.Add(b);
        }
        if (candidates.Count < MinSquad) return false;

        candidates.Sort((a, b) => Flat(a.transform.position, home.center).CompareTo(Flat(b.transform.position, home.center)));
        int want = Mathf.Min(candidates.Count, Random.Range(MinSquad, MaxSquad + 1));

        var s = new Squad { home = home, faction = home.faction, target = target, targetName = targetName, targetFaction = targetFaction, started = want };
        for (int i = 0; i < want; i++)
        {
            var m = candidates[i];
            s.squad.Members.Add(m);
            m.SetRaid(s.squad);
        }
        s.squad.Anchor = home.center;
        s.squad.Goal = target;
        _squads.Add(s);

        Debug.Log($"[Raid] отряд фракции {Factions.Russian(home.faction)} ({want}) выступил к ({target.x:0},{target.z:0}) — {targetName}, из лагеря ({home.center.x:0},{home.center.z:0})");

        // T-002: налёт повышает дефицит ресурсов в регионе цели (железо, ткань, верёвка)
        string[] scarceRes = { "железо", "ткань", "верёвка" };
        foreach (var res in scarceRes)
        {
            float cur = Trader.GetScarcity(res);
            Trader.SetScarcity(res, Mathf.Min(cur * 1.3f, 3f)); // растёт до ×3, затухает со временем
        }
        Debug.Log($"[T-002] налёт: дефицит ресурсов повышен в регионе ({target.x:0},{target.z:0})");

        return true;
    }

    private static float Flat(Vector3 a, Vector3 b)
    {
        return new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}
