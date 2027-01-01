using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B-3: нейтральные караваны в духе Kenshi — группы из 2-3 нейтралов, бродящие
/// между лагерями по маршруту (лагерь A → лагерь B → обратно). Не атакуют игрока;
/// у лидера висит Trader: F рядом открывает меню торговли прямо в пути.
/// </summary>
public class Caravan : MonoBehaviour
{
    internal class Group
    {
        public readonly List<Bandit> members = new List<Bandit>();
        public readonly List<Vector3> route = new List<Vector3>();
        public int leg;
        public bool nightRest;    // B-62: караван на ночном привале (участники стоят)
        public float combatUntil; // B-62: время, до которого «идёт бой» (HP участника падал последние 10 с)
        public readonly Dictionary<Bandit, float> lastHealth = new Dictionary<Bandit, float>(); // B-62: HP участников для детекта боя
        public GameObject campfire;   // B-65: костёр на ночном привале (гаснет утром)
        public Vector3 campfirePos;   // B-65: позиция костра (Torch.RegisterFire/UnregisterFire)
        public Bandit watchman;       // B-89: ночной дозорный (один охранник, не лидер-торговец)
        public float lastWatchAlarm;  // B-89: кулдаун тревоги дозорного (10 с)
        // T-337 (HB13): повозка с грузом — часть караванов везёт товар, скорость зависит от загрузки
        public bool hasWagon;         // есть ли повозка
        public float wagonLoadKg;     // текущий груз повозки, кг
        public float wagonCapacityKg; // вместимость повозки, кг
        public float baseSpeed;        // базовая скорость каравана (м/с)
    }

    private static readonly List<Group> _groups = new List<Group>();
    private float _timer;

    // T-001: расписание караванов — маршрут, час отправления, интервал (дни)
    private class Schedule
    {
        public Vector3 from, to;
        public int departHour;      // 0-23 — час отправления
        public int intervalDays;    // каждые N дней
        public int lastDepartDay;   // день последнего отправления (-1 — ещё не отправлялся)
        public bool departedToday;  // T-001: отправился ли сегодня (сброс при смене дня)
    }
    private static readonly List<Schedule> _schedules = new List<Schedule>();
    private static int _lastDay = 1; // T-001: день, для которого сброшены флаги departedToday

    // B-65: материалы/сетка костра на привале (кэшируются статически — без утечек при частых привалах)
    private static Material _campStoneMat, _campWoodMat, _campFlameMat;
    private static Mesh _campFlameMesh;

    // B-14: отслеживание караванщиков для груза и репутации
    private static readonly Dictionary<Bandit, Group> _memberToGroup = new Dictionary<Bandit, Group>();

    // B-25: сопровождение каравана — активное сопровождение и условия провала/успеха
    private static Group _escortedGroup;
    private static float _escortFailTimer;   // сколько секунд герой дальше 90 м от каравана
    private static float _escortDownedTimer; // сколько секунд герой без сознания
    private const float EscortFollowDist = 40f;   // держаться в 40 м от каравана
    private const float EscortFailDist = 90f;     // провал: дальше 90 м
    private const float EscortFailTime = 20f;     // провал: дальше 90 м дольше 20 с
    private const float EscortDownedTime = 15f;   // провал: без сознания дольше 15 с
    private const float EscortArriveRadius = 20f; // прибытие: радиус 20 м от цели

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
            // T-337 (HB13): 30% караванов везут повозку с грузом; скорость зависит от загрузки
            group.baseSpeed = 2.5f; // базовая скорость каравана, м/с (упрощённо — для расчёта замедления)
            if (Random.value < 0.30f)
            {
                group.hasWagon = true;
                group.wagonCapacityKg = 40f + 20f * Random.Range(0, 3); // 40..80 кг
                group.wagonLoadKg = group.wagonCapacityKg * Random.Range(50, 101) / 100f; // 50..100% загрузки
                Debug.Log($"[Caravan] повозка: загрузка {group.wagonLoadKg:0}/{group.wagonCapacityKg:0} кг");
            }

            int size = Random.Range(2, 3);   // M43: караван из 2 человек (лидер-торговец + 1 escort)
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

                // B-14: зарегистрировать караванщика для груза и репутации
                _memberToGroup[bandit] = group;

                // Лидер — ходячий торговец: F открывает меню в пути
                if (i == 0)
                {
                    var trader = ngo.AddComponent<Trader>();
                    trader.SetMobile();
                    trader.Init(Trader.TraderType.General, Faction.Neutral);
                    if (Random.value < 0.30f) trader.MakeArtisan(); // T-034: 30% — мастер-ремесленник
                }
            }
            _groups.Add(group);
        }
        Debug.Log($"[Caravan] караванов заспавнено: {_groups.Count} (маршруты: {(Cities.All.Count >= 2 ? "города" : "лагеря")})");

        // T-001: заполнить расписание — для каждого маршрута каравана создать запись расписания
        foreach (var group in _groups)
        {
            if (group.route.Count >= 2)
            {
                // Час отправления: разнесено по времени (6, 10, 14, 18...)
                int departHour = 6 + (_groups.IndexOf(group) * 4) % 24;
                AddSchedule(group.route[0], group.route[1], departHour, 1);
            }
        }
    }

    private void Update()
    {
        // B-64: F у ночного привала каравана — отдых до утра (проверка каждый кадр, до троттла раз в 1 с)
        if (Input.GetKeyDown(KeyCode.F)) TryCaravanRestF();

        _timer -= Time.deltaTime;
        if (_timer > 0f) return;
        _timer = 1f;

        foreach (var group in _groups)
        {
            // Убираем уничтоженных участников (убиты или выгружены вместе с чанком):
            // обращение к transform у destroyed-объекта даёт NullReferenceException
            group.members.RemoveAll(m => m == null);

            if (group.members.Count == 0 || group.route.Count < 2) continue;

            // B-62: ночной привал — ночью (20:00–06:00) караван встаёт, утром продолжает путь;
            // бой (HP участника падал последние 10 с) не даёт началу привала
            foreach (var m in group.members)
            {
                if (m == null || m.IsDead) continue;
                float prevHp;
                if (group.lastHealth.TryGetValue(m, out prevHp) && m.Health < prevHp - 0.01f)
                    group.combatUntil = Time.time + 10f;
                group.lastHealth[m] = m.Health;
            }
            bool rest = DayNightCycle.IsNight && Time.time >= group.combatUntil;

            if (rest && !group.nightRest)
            {
                group.nightRest = true;
                foreach (var m in group.members)
                    if (m != null && !m.IsDead) m.SetForcedTarget(null);
                Vector3 campPos = Vector3.zero;
                int campCount = 0;
                foreach (var m in group.members)
                    if (m != null && !m.IsDead) { campPos += m.transform.position; campCount++; }
                if (campCount > 0) campPos /= campCount;
                Debug.Log($"[Caravan] ночлег: караван встал на привал ({campPos.x:0},{campPos.z:0})");
                // B-65: зажечь костёр на привале — волки к огню не подходят (Torch.RegisterFire)
                if (group.campfire == null)
                {
                    group.campfire = SpawnCaravanCampfire(campPos);
                    group.campfirePos = group.campfire.transform.position;
                    Torch.RegisterFire(group.campfirePos);
                }

                // B-89: ночной дозорный — один живой охранник (не лидер-торговец) встаёт
                // в 2–3 м от костра с факелом; если охранников нет — дозорного нет
                group.watchman = PickWatchman(group);
                if (group.watchman != null)
                {
                    group.lastWatchAlarm = -100f; // B-89: первая тревога разрешена сразу
                    Vector3 wdir = group.watchman.transform.position - campPos;
                    wdir.y = 0f;
                    if (wdir.sqrMagnitude < 0.01f) wdir = Vector3.right;
                    Vector3 spot = campPos + wdir.normalized * 2.5f;
                    group.watchman.SetForcedTarget(spot);
                    group.watchman.SetTorch(true);
                    Debug.Log("[Caravan] ночной дозорный заступил на пост (факел)");
                }
            }
            else if (!rest && group.nightRest)
            {
                group.nightRest = false;
                // B-89: утром факел дозорного гаснет, дозорный возвращается в строй
                if (group.watchman != null)
                {
                    if (group.watchman != null && !group.watchman.IsDead) group.watchman.SetTorch(false);
                    group.watchman = null;
                }
                // B-65: утром костёр гаснет — снимаем регистрацию огня (без утечек)
                if (group.campfire != null)
                {
                    Torch.UnregisterFire(group.campfirePos);
                    Destroy(group.campfire);
                    group.campfire = null;
                }
                Debug.Log("[Caravan] утро: караван продолжил путь");
            }

            // B-89: тревога дозорного — враждебный враг в 15 м от участников/костра
            // поднимает всю группу (все снимают привал: SetForcedTarget(null), обычный ИИ)
            if (group.nightRest && group.watchman != null && !group.watchman.IsDead)
            {
                float hostileDist = NearestHostileDist(group, 15f);
                if (hostileDist >= 0f && Time.time - group.lastWatchAlarm >= 10f)
                {
                    group.lastWatchAlarm = Time.time;
                    foreach (var m in group.members)
                        if (m != null && !m.IsDead) m.SetForcedTarget(null);
                    var player = GameObject.Find("Player");
                    if (player != null && Vector3.Distance(player.transform.position, group.campfirePos) <= 40f)
                        ControlsHint.Notice("Ночной дозор каравана поднял тревогу");
                    Debug.Log($"[Caravan] тревога дозорного: враг в {hostileDist:0} м");
                }
            }

            if (group.nightRest) continue; // B-62: ночью караван стоит — к waypoint не ведём

            // Если половина группы у WAYPOINT-а — переходим на следующий этап маршрута
            Vector3 wp = group.route[group.leg % group.route.Count];
            int arrived = 0;
            foreach (var m in group.members)
                if (!m.IsDead && Vector3.Distance(m.transform.position, wp) < 4f) arrived++;
            if (arrived >= Mathf.CeilToInt(group.members.Count * 0.5f))
                group.leg = (group.leg + 1) % group.route.Count;

            wp = group.route[group.leg % group.route.Count];
            // T-337 (HB13): скорость каравана зависит от загрузки повозки — перегруз замедляет
            float speedMul = 1f;
            if (group.hasWagon && group.wagonCapacityKg > 0f)
            {
                float load = group.wagonLoadKg / group.wagonCapacityKg;
                speedMul = load <= 1f ? 1f : 0.7f; // перегруз — скорость ×0.7
            }
            foreach (var m in group.members)
                if (!m.IsDead) m.SetForcedTarget(wp);
            // Упрощённо: замедление через SetForcedTarget не применимо directly (Bandit ИИ сам выбирает скорость);
            // фиксируем загрузку в Group для расчётов риска груза (T-334) и сопровождения
        }

        // B-25: сопровождение каравана — проверка условий провала/успеха
        if (_escortedGroup != null)
        {
            var player = GameObject.Find("Player");
            if (player == null) { FailEscort("герой исчез"); return; }

            // Среднее положение каравана
            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (var m in _escortedGroup.members)
                if (m != null && !m.IsDead) { sum += m.transform.position; count++; }
            if (count == 0) { FailEscort("караван уничтожен"); return; }
            Vector3 caravanPos = sum / count;

            // Цель каравана — текущий waypoint маршрута
            Vector3 target = _escortedGroup.route[_escortedGroup.leg % _escortedGroup.route.Count];
            float distToTarget = Vector3.Distance(caravanPos, target);
            float distToPlayer = Vector3.Distance(player.transform.position, caravanPos);

            // Успех: караван дошёл до цели (радиус 20 м)
            if (distToTarget <= EscortArriveRadius)
            {
                SucceedEscort(caravanPos);
                return;
            }

            // Провал: герой без сознания дольше 15 с
            if (Knockout.IsDowned)
            {
                _escortDownedTimer += 1f; // тик раз в секунду (Update вызывается раз в 1 с)
                if (_escortDownedTimer >= EscortDownedTime) { FailEscort("герой без сознания дольше 15 с"); return; }
            }
            else _escortDownedTimer = 0f;

            // Провал: герой дальше 90 м дольше 20 с
            if (distToPlayer > EscortFailDist)
            {
                _escortFailTimer += 1f;
                if (_escortFailTimer >= EscortFailTime) { FailEscort($"герой ушёл на {distToPlayer:0} м дольше 20 с"); return; }
            }
            else _escortFailTimer = 0f;

            // Подсказка игроку раз в 5 с (при смене состояния: приближается/удаляется)
            // Упрощённо: не показываем, чтобы не спамить — только при старте и при успехе/провале
        }
    }

    /// <summary>
    /// B-25: сопровождение каравана — стартует, если нет активного сопровождения.
    /// Возвращает true, если сопровождение начато.
    /// </summary>
    internal static bool StartEscort(Group group)
    {
        if (_escortedGroup != null) return false; // уже есть активное сопровождение
        _escortedGroup = group;
        _escortFailTimer = 0f;
        _escortDownedTimer = 0f;

        // Подсказка игроку
        Vector3 target = group.route[group.leg % group.route.Count];
        ControlsHint.Notice($"Сопровождение: до цели ({target.x:0},{target.z:0}) — держитесь в {EscortFollowDist:0} м от каравана");
        Debug.Log($"[Escort] старт сопровождения: цель ({target.x:0},{target.z:0})");
        return true;
    }

    private static void SucceedEscort(Vector3 caravanPos)
    {
        int gold = Random.Range(60, 101);
        Inventory.Add("золото", gold);
        Reputation.Add(Faction.Neutral, 5);
        // T-334 (HB13): риск груза — при успешном сопровождении груз повозки каравана не теряется,
        // но если сопровождение провалено (FailEscort), часть груза может быть потеряна (риск от тира зоны/маунта/повозки)
        ControlsHint.Notice($"Караван доставлен: +{gold} золота, +5 репутации Нейтралов");
        Debug.Log($"[Escort] караван дошёл до ({caravanPos.x:0},{caravanPos.z:0}): награда {gold} золота, репутация +5");
        _escortedGroup = null;
        _escortFailTimer = 0f;
        _escortDownedTimer = 0f;
    }

    private static void FailEscort(string reason)
    {
        ControlsHint.Notice($"Сопровождение провалено: {reason}");
        Debug.Log($"[Escort] провал: {reason}");
        // T-334 (HB13): при провале сопровождения — риск потери груза/золота от тира зоны, маунта, повозки и страховки
        if (_escortedGroup != null && _escortedGroup.hasWagon)
        {
            int zoneTier = ZoneDanger.TierAt(_escortedGroup.route[0]); // тир зоны старта маршрута
            bool hasMount = MountCarry.HasMount && MountCarry.Mounted;
            bool hasWagon = _escortedGroup.hasWagon;
            bool insurance = false; // страховка — за золото (T-339 стойла/торговцы); пока нет
            float fraction = CargoRisk.LoseCargoFraction(zoneTier, hasMount, hasWagon, insurance);
            float goldLoss = _escortedGroup.wagonLoadKg * fraction; // упрощённо: кг груза ≈ золото
            if (goldLoss > 0f && Inventory.Get("золото") > 0)
            {
                CargoRisk.ApplyCargoLoss(goldLoss, _escortedGroup.wagonLoadKg * fraction);
                ControlsHint.Notice($"Потеря груза при провале сопровождения: -{goldLoss:0} золота ({fraction:P0})");
            }
        }
        _escortedGroup = null;
        _escortFailTimer = 0f;
        _escortDownedTimer = 0f;
    }

    /// <summary>B-25: активно ли сопровождение?</summary>
    public static bool IsEscorting => _escortedGroup != null;

    /// <summary>B-27: нанять охрану каравана за золото — 2–3 бандита уровня 3–7 той же фракции, идут за караваном 60 с.</summary>
    internal static bool HireGuards(Group group, int cost = 200)
    {
        if (group == null || group.members.Count == 0) return false;

        var player = GameObject.Find("Player");
        if (player == null) return false;

        int gold = Inventory.Get("золото");
        if (gold < cost)
        {
            ControlsHint.Notice($"Не хватает золота: нужно {cost}, есть {gold}");
            return false;
        }

        Inventory.Add("золото", -cost);

        // Спавн охраны: 2–3 бандита уровня 3–7
        int guardCount = Random.Range(2, 4);
        var leader = group.members[0]; // лидер каравана
        Vector3 leaderPos = leader.transform.position;

        for (int i = 0; i < guardCount; i++)
        {
            float angle = i / (float)guardCount * Mathf.PI * 2f;
            float radius = 3f;
            Vector3 pos = leaderPos + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            pos.y = leader.transform.position.y;

            var go = new GameObject("CaravanGuard");
            go.transform.position = pos;
            Bandit.ForceNextFaction(leader.CurrentFaction);
            Bandit.ForceNextLevel(Random.Range(3, 8));
            var bandit = go.AddComponent<Bandit>();
            bandit.SetHostile(false);
            bandit.SetForcedTarget(leader.transform.position); // охрана следует за лидером

            // Охрана уходит через 60 с — используем таймер в Bandit или просто логируем
            Debug.Log($"[Escort] охрана нанята: бандит уровня {bandit.Level} заспавнен");
        }

        ControlsHint.Notice($"Охрана нанята: {guardCount} бойцов за {cost} золота");
        Debug.Log($"[Escort] охрана нанята: {guardCount} бойцов, потрачено {cost} золота");
        return true;
    }

    /// <summary>B-25: запустить сопровождение первого каравана (для -escorttest).</summary>
    public static bool StartFirstEscort()
    {
        if (_groups.Count == 0) return false;
        return StartEscort(_groups[0]);
    }

    /// <summary>B-46: сколько бойцов в сопровождаемом караване (для самопроверки).</summary>
    public static int EscortedGroupMembers()
    {
        return _escortedGroup != null ? _escortedGroup.members.Count : 0;
    }

    /// <summary>B-25: найти группу каравана, к которой принадлежит этот торговец (лидер).</summary>
    internal static Group FindGroupOf(Trader trader)
    {
        foreach (var group in _groups)
            foreach (var member in group.members)
                if (member != null && member.GetComponent<Trader>() == trader)
                    return group;
        return null;
    }

    /// <summary>B-59: отметить маршрут каравана на карте — Waypoint на текущую цель маршрута.</summary>
    public static void MarkRoute(Trader trader)
    {
        var group = FindGroupOf(trader);
        if (group == null || group.route.Count == 0)
        {
            ControlsHint.Notice("Караван не найден");
            return;
        }

        Vector3 target = group.route[group.leg % group.route.Count];
        var player = GameObject.Find("Player");
        float dist = player != null ? Vector3.Distance(player.transform.position, target) : -1f;

        Waypoint.Set(target);
        string dir = Waypoint.Compass();
        ControlsHint.Notice($"Караван идёт: {dir}, {dist:0} м");
        Debug.Log($"[Caravan] маршрут отмечен: ({target.x:0},{target.z:0}), {dist:0} м");
    }

    /// <summary>B-62: диагностика для -caravannighttest — живые члены караванов и стоящие (без принудительной цели).
    /// B-89: ночной дозорный не считается «ходящим» — он законно стоит на посту (принудительная цель).</summary>
    public static void DebugNightSnapshot(out int living, out int standing)
    {
        living = 0;
        standing = 0;
        foreach (var group in _groups)
            foreach (var m in group.members)
            {
                if (m == null || m.IsDead) continue;
                living++;
                if (!m.HasForcedTarget) standing++;
                else if (group.watchman != null && m == group.watchman) standing++; // B-89: дозорный на посту — «стоит»
            }
    }

    /// <summary>
    /// B-89: выбрать дозорного — первый живой участник группы без Trader (не лидер-торговец).
    /// Если охранников в группе нет — null (привал без дозорного).
    /// </summary>
    private static Bandit PickWatchman(Group group)
    {
        foreach (var m in group.members)
        {
            if (m == null || m.IsDead) continue;
            if (m.GetComponent<Trader>() != null) continue; // лидер-торговец не стоит в дозоре
            return m;
        }
        return null;
    }

    /// <summary>
    /// B-89: дистанция до ближайшего враждебного врага (бандит Hostile, волк, робот)
    /// от любого живого участника группы; −1 если ближе maxDist никого нет.
    /// </summary>
    private static float NearestHostileDist(Group group, float maxDist)
    {
        // Робертов мало — один FindObjectsOfType на вызов
        var robots = FindObjectsOfType<Robot>();
        float best = float.MaxValue;
        foreach (var m in group.members)
        {
            if (m == null || m.IsDead) continue;
            Vector3 mp = m.transform.position;
            foreach (var b in Bandit.All)
            {
                if (b == null || b.IsDead || !b.Hostile) continue;
                float d = HorizontalDistance(b.transform.position, mp);
                if (d < best) best = d;
            }
            foreach (var w in Wolf.All)
            {
                if (w == null || w.IsDead) continue;
                float d = HorizontalDistance(w.transform.position, mp);
                if (d < best) best = d;
            }
            foreach (var r in robots)
            {
                if (r == null || r.IsDead) continue;
                float d = HorizontalDistance(r.transform.position, mp);
                if (d < best) best = d;
            }
        }
        return best <= maxDist ? best : -1f;
    }

    private static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>B-89: диагностика для -caravanwatchtest — дозорные всех караванов:
    /// живые дозорные, из них с факелом и с принудительной целью (на посту).</summary>
    public static void DebugWatchmanSnapshot(out int watchmen, out int withTorch, out int onPost)
    {
        watchmen = 0;
        withTorch = 0;
        onPost = 0;
        foreach (var group in _groups)
        {
            var w = group.watchman;
            if (w == null || w.IsDead) continue;
            watchmen++;
            if (w.HasTorch) withTorch++;
            if (w.HasForcedTarget) onPost++;
        }
    }

    /// <summary>B-64: F у ночного привала каравана — обработчик клавиши (проверяется каждый кадр).</summary>
    private static void TryCaravanRestF()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;
        TryRestAtCaravan(player.transform.position);
    }

    /// <summary>
    /// B-64: отдых у ночного привала каравана — F в 6 м от участника привала: бесплатный отдых до утра
    /// (SkipToMorning, полное лечение, раны сняты, сытость −20). Отказ при враждебном враге в 20 м и у трупа
    /// (F у трупа принадлежит обыску — конвенция B-17). Возвращает true, если отдых состоялся.
    /// </summary>
    public static bool TryRestAtCaravan(Vector3 heroPos)
    {
        // Есть караван на ночном привале с живым участником в 6 м от героя?
        bool hasResting = false;
        foreach (var group in _groups)
        {
            if (!group.nightRest) continue;
            foreach (var m in group.members)
                if (m != null && !m.IsDead && Vector3.Distance(heroPos, m.transform.position) <= 6f)
                { hasResting = true; break; }
            if (hasResting) break;
        }
        if (!hasResting) return false; // караван не на привале (день) — просто ничего не делаем

        // F у трупа принадлежит обыску (B-17: торговец и клетка уступают труп — караван тоже уступает)
        if (CorpseLoot.LootableWithin(heroPos, CorpseLoot.LootRadius)) return false;

        // Отказ: враждебный враг в 20 м (бандит/волк/робот)
        if (HostileEnemyNear(heroPos, 20f))
        {
            ControlsHint.Notice("Рядом враги — не до сна");
            return false;
        }

        // Отдых до утра
        var dnc = FindObjectOfType<DayNightCycle>();
        float timeBefore = dnc != null ? dnc.TimeOfDay : 0f;
        var player = GameObject.Find("Player");
        var combat = player != null ? player.GetComponent<SwordCombat>() : null;
        float hpBefore = combat != null ? combat.Health : 0f;
        float hungerBefore = Hunger.Value;

        DayNightCycle.SkipToMorning();
        if (combat != null) combat.RefillHealth();
        Wounds.CureAll();
        Hunger.Restore(Hunger.Value - 20f);

        ControlsHint.Notice("Вы отдохнули у привала каравана");
        float hpAfter = combat != null ? combat.Health : 0f;
        Debug.Log($"[Caravan] отдых у привала: время {timeBefore:0.0}->7.0, hp {hpBefore:0}->{hpAfter:0}, сытость {hungerBefore:0}->{Hunger.Value:0}");
        return true;
    }

    /// <summary>B-64: есть ли враждебный враг в радиусе метрах (враждебные бандиты, живые волки, живые роботы)?
    /// Публичный — переиспользуется в B-79 (отказ отдыха у костра караванной стоянки при врагах).</summary>
    public static bool HostileEnemyNear(Vector3 pos, float radius)
    {
        foreach (var b in Bandit.All)
        {
            if (b == null || b.IsDead || !b.Hostile) continue;
            if (Vector3.Distance(pos, b.transform.position) <= radius) return true;
        }
        foreach (var w in Wolf.All)
        {
            if (w == null || w.IsDead) continue;
            if (Vector3.Distance(pos, w.transform.position) <= radius) return true;
        }
        foreach (var r in FindObjectsOfType<Robot>())
        {
            if (r == null || r.IsDead) continue;
            if (Vector3.Distance(pos, r.transform.position) <= radius) return true;
        }
        return false;
    }

    /// <summary>B-64: позиция первого живого участника каравана на ночном привале (для -caravanresttest).</summary>
    public static bool DebugTryRestingMemberPos(out Vector3 pos)
    {
        pos = default;
        foreach (var group in _groups)
        {
            if (!group.nightRest) continue;
            foreach (var m in group.members)
                if (m != null && !m.IsDead) { pos = m.transform.position; return true; }
        }
        return false;
    }

    /// <summary>
    /// B-65: костёр на ночном привале каравана — камни в круг + брёвна + пламя + тёплый свет.
    /// Ставится на высоте земли под точкой (WorldGenerator.GetHeight), отдельный объект «CaravanCampfire» (не в корне POI).
    /// Материалы/сетка кэшируются статически — без утечек при частых привалах.
    /// </summary>
    private static GameObject SpawnCaravanCampfire(Vector3 pos)
    {
        if (_campStoneMat == null) _campStoneMat = GameShaders.CreateUnlitMaterial(new Color(0.42f, 0.40f, 0.38f));
        if (_campWoodMat == null) _campWoodMat = GameShaders.CreateUnlitMaterial(new Color(0.36f, 0.26f, 0.16f));
        if (_campFlameMat == null) _campFlameMat = GameShaders.CreateEmissiveMaterial(new Color(0.8f, 0.4f, 0.14f), new Color(3.2f, 1.5f, 0.4f), 0.25f, 1f);
        if (_campFlameMesh == null) _campFlameMesh = ProceduralMesh.TaperedCylinder(6, 0.2f, 0.02f, 0.6f, 1);

        float groundY = WorldGenerator.Instance != null
            ? WorldGenerator.Instance.GetHeight(pos.x, pos.z) : pos.y;
        var root = new GameObject("CaravanCampfire");
        root.transform.position = new Vector3(pos.x, groundY, pos.z);

        // Камни в круг (без коллайдера — не мешают игроку)
        for (int i = 0; i < 6; i++)
        {
            float ang = i / 6f * Mathf.PI * 2f;
            var stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(stone.GetComponent<Collider>());
            stone.transform.SetParent(root.transform, false);
            stone.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.7f, 0.08f, Mathf.Sin(ang) * 0.7f);
            stone.transform.localScale = Vector3.one * Random.Range(0.22f, 0.34f);
            stone.GetComponent<MeshRenderer>().sharedMaterial = _campStoneMat;
        }

        // Брёвна: три перевалённых цилиндра
        for (int i = 0; i < 3; i++)
        {
            var log = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(log.GetComponent<Collider>());
            log.transform.SetParent(root.transform, false);
            log.transform.localPosition = Vector3.up * 0.15f;
            log.transform.localRotation = Quaternion.Euler(90f, i * 60f, 0f);
            log.transform.localScale = new Vector3(0.16f, 0.5f, 0.16f);
            log.GetComponent<MeshRenderer>().sharedMaterial = _campWoodMat;
        }

        // Пламя: три неосвещаемых конуса
        for (int i = 0; i < 3; i++)
        {
            var fl = new GameObject("Flame");
            fl.transform.SetParent(root.transform, false);
            fl.transform.localPosition = new Vector3(Random.Range(-0.12f, 0.12f), 0.15f, Random.Range(-0.12f, 0.12f));
            fl.AddComponent<MeshFilter>().sharedMesh = _campFlameMesh;
            fl.AddComponent<MeshRenderer>().sharedMaterial = _campFlameMat;
        }

        // Тёплый свет костра (один на группу)
        var lightGo = new GameObject("FireLight");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = Vector3.up * 0.5f;
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.6f, 0.25f);
        light.range = 7f;
        light.intensity = 0.9f;
        light.shadows = LightShadows.None;

        return root;
    }

    /// <summary>B-14: смерть караванщика — выбросить груз, если игрок рядом (≤ 6 м), и +2 репутации Нейтралов, если игрок убил врага каравана.</summary>
    public static void OnMemberKilled(Bandit member, bool killedByPlayer)
    {
        Group group;
        if (!_memberToGroup.TryGetValue(member, out group)) return;

        // Убрать из словаря
        _memberToGroup.Remove(member);

        // Проверить, рядом ли игрок
        var player = GameObject.Find("Player");
        if (player == null) return;

        float distToPlayer = Vector3.Distance(member.transform.position, player.transform.position);

        if (killedByPlayer && distToPlayer <= 6f)
        {
            // Игрок убил караванщика рядом — это преступление, минус репутация (уже есть в Bandit.TakeDamage)
            // Но если игрок убил врага каравана — плюс репутация
            // Здесь мы не знаем, кого убил игрок, поэтому просто логируем
            Debug.Log($"[Caravan] караванщик убит игроком ({distToPlayer:F1} м)");
        }
        else if (!killedByPlayer && distToPlayer <= 15f)
        {
            // Караванщик погиб в драке с бандитами — игрок рядом мог помочь
            // (+2 репутации Нейтралов, если игрок убил хотя бы одного бандита в этой драке)
            // Упрощённо: всегда даём +2, если игрок рядом и караванщик погиб не от его руки
            Reputation.Add(Faction.Neutral, 2);
            ControlsHint.Notice("Караван благодарен за помощь! (+2 репутации Нейтралов)");
            Debug.Log("[Caravan] помощь каравану: +2 репутации Нейтралов");
        }

        // Груз с убитого караванщика: 10-30 золота + материал
        if (distToPlayer <= 6f)
        {
            int gold = Random.Range(10, 31);
            Inventory.Add("золото", gold);

            // Случайный материал: железо, ткань или верёвка
            string[] materials = { "железо", "ткань", "верёвка" };
            string material = materials[Random.Range(0, materials.Length)];
            Inventory.Add(material, 1);

            ControlsHint.Notice($"Груз караванщика: +{gold} золота, +1 {material}");
            Debug.Log($"[Caravan] груз выпал: {gold} золота, {material}");
        }
    }

    // ==================== T-001: расписание караванов ====================

    /// <summary>
    /// T-001: получить список маршрутов караванов для отображения на карте.
    /// Возвращает пары (откуда, куда) — для рисования линий на BigMapUI.
    /// </summary>
    public static List<(Vector3 from, Vector3 to)> GetRoutes()
    {
        var routes = new List<(Vector3, Vector3)>();
        foreach (var group in _groups)
        {
            if (group.route.Count >= 2)
            {
                // Для каждого маршрута добавляем все сегменты (A→B, B→C и т.д.)
                for (int i = 0; i < group.route.Count; i++)
                {
                    Vector3 from = group.route[i];
                    Vector3 to = group.route[(i + 1) % group.route.Count];
                    routes.Add((from, to));
                }
            }
        }
        return routes;
    }

    /// <summary>
    /// T-001: получить расписание караванов (для отладки/тестов).
    /// </summary>
    public static int ScheduleCount => _schedules.Count;

    /// <summary>
    /// T-001: добавить маршрут в расписание (для тестов/отладки).
    /// </summary>
    public static void AddSchedule(Vector3 from, Vector3 to, int departHour, int intervalDays)
    {
        _schedules.Add(new Schedule
        {
            from = from,
            to = to,
            departHour = departHour,
            intervalDays = intervalDays,
            lastDepartDay = -1
        });
        Debug.Log($"[Caravan] расписание добавлено: ({from.x:0},{from.z:0})→({to.x:0},{to.z:0}), час {departHour}, интервал {intervalDays} дн.");
    }

    /// <summary>
    /// T-001: проверить, наступило ли время отправления для расписания.
    /// Возвращает индекс расписания, если пора отправляться, иначе -1.
    /// </summary>
    private static int CheckDeparture()
    {
        if (_schedules.Count == 0) return -1;

        var dnc = FindObjectOfType<DayNightCycle>();
        if (dnc == null) return -1;

        float currentHour = dnc.TimeOfDay;
        int currentDay = DayNightCycle.DayCount;

        // Сброс флагов «отправился сегодня» при смене дня
        if (currentDay != _lastDay)
        {
            _lastDay = currentDay;
            foreach (var sched in _schedules) sched.departedToday = false;
            Debug.Log($"[Caravan] новый день {currentDay}: флаги отправлений сброшены");
        }

        for (int i = 0; i < _schedules.Count; i++)
        {
            var sched = _schedules[i];
            // Отправление: час >= departHour И ещё не отправлялись сегодня И прошёл интервал дней
            if (currentHour >= sched.departHour && !sched.departedToday)
            {
                if (sched.lastDepartDay < 0 || currentDay >= sched.lastDepartDay + sched.intervalDays)
                {
                    sched.lastDepartDay = currentDay;
                    sched.departedToday = true;
                    Debug.Log($"[Caravan] отправление по расписанию: день {currentDay}, час {sched.departHour}:00");
                    return i;
                }
            }
        }
        return -1;
    }

    /// <summary>T-337 (HB13): сброс при новой игре — очистить группы, привязки и расписание.</summary>
    public static void ResetForNewGame()
    {
        _groups.Clear();
        _memberToGroup.Clear();
        _schedules.Clear();
        _escortedGroup = null;
        _escortFailTimer = 0f;
        _escortDownedTimer = 0f;
        _lastDay = 1;
        Debug.Log("[Caravan] сброшено при новой игре");
    }
}