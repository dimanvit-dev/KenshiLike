using UnityEngine;

/// <summary>
/// Автопилот-прокачка: герой сам ищет врагов, идёт к ним, бьёт мечом, перевязывается
/// бинтами и надевает лучшее снаряжение из добычи. Включается клавишей Y.
/// Движение и удар не дублируют логику: PlayerController получает внешний вектор
/// движения, SwordCombat — вызов TryAttack, Healing — TryStart.
/// </summary>
public class AutoPilot : MonoBehaviour
{
    [Header("Обзор")]
    [SerializeField] private float scanRadius = 70f;
    [SerializeField] private float reScanInterval = 0.5f;

    [Header("Бой")]
    [SerializeField] private float retreatBelow = 0.45f;  // доля HP, ниже которой герой отходит и лечится
    [SerializeField] private float standoff = 2.0f;       // держимся на этой дистанции
    [SerializeField] private float chargeDistance = 9f;   // дальше — бежим, ближе — шаг

    private SwordCombat _combat;
    private PlayerController _move;
    private Healing _healing;
    private WorldGenerator _world;

    private Transform _target;
    private float _scanTimer;
    private Vector3 _waypoint;
    private float _waypointTimer;
    private float _lootTimer;
    private float _stuckTimer;
    private float _hungerCd;
    private float _debugTimer = 3f;
    private float _backstepTimer;
    private Vector3 _lastPos;

    public static bool Active { get; private set; }
    public static string Goal { get; private set; } = "";

    private void Awake()
    {
        _combat = GetComponent<SwordCombat>();
        _move = GetComponent<PlayerController>();
        _healing = GetComponent<Healing>();
        _lastPos = transform.position;

        // Режим «герой играет сам» можно включить сразу: KenshiLike.exe -autopilot
        foreach (var arg in System.Environment.GetCommandLineArgs())
            if (arg == "-autopilot" || arg == "--autopilot")
            {
                Active = true;
                Goal = "поиск врагов";
            }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Y))
        {
            Active = !Active;
            if (!Active) Stop();
            ControlsHint.Notice(Active
                ? "Автопилот включён: герой воюет сам (Y — выключить)"
                : "Автопилот выключен");
        }

        if (!Active || _combat == null || _move == null) return;
        if (Knockout.IsDowned) { _move.ClearExternalInput(); Goal = "без сознания"; return; }
        if (_combat.Health <= 0f) { Stop(); return; }

        // Пока открыт крафт или большая карта, герой стоит на месте
        if (CraftingUI.IsOpen || BigMapUI.IsOpen)
        {
            _move.SetExternalInput(Vector3.zero, false);
            Goal = CraftingUI.IsOpen ? "крафт" : "карта";
            return;
        }

        if (_world == null) _world = FindObjectOfType<WorldGenerator>();

        // Мир чанкенный и бесконечный — возврата «к центру» больше нет;
        // страховка только от выхода за пределы генерации (дальше 4 км от старта)
        if (Mathf.Abs(transform.position.x) > 4000f || Mathf.Abs(transform.position.z) > 4000f)
        {
            Vector3 back = new Vector3(-transform.position.x, 0f, -transform.position.z).normalized;
            _move.SetExternalInput(back, true);
            Goal = "возврат к обжитым землям";
            return;
        }

        _scanTimer -= Time.deltaTime;
        if (_scanTimer <= 0f)
        {
            _scanTimer = reScanInterval;
            Scan();
        }

        _lootTimer -= Time.deltaTime;
        if (_lootTimer <= 0f)
        {
            _lootTimer = 1.5f;
            OptimizeLoadout();
        }

        // 1) Ранен — перевязка на ходу: канал не требует стоять, иначе погоня его сбивает
        if (_healing != null && _healing.IsChanneling)
        {
            if (_target != null && HostilesWithin(12f) > 0)
                _move.SetExternalInput(ChooseRetreatDirection(_target.position), true);
            else
                _move.SetExternalInput(Vector3.zero, false);

            Goal = "перевязка";
            return;
        }

        float healthRatio = _combat.Health / _combat.MaxHealth;
        if (healthRatio < retreatBelow)
        {
            bool canHeal = Inventory.Get(Healing.BandageItem) > 0;
            int enemiesNear = HostilesWithin(10f);

            // Начинаем перевязку сразу и одновременно уходим — так её не сбивают
            if (canHeal && _healing != null && _healing.CanStart())
            {
                if (_healing.TryStart(true)) Goal = "перевязка";
            }

            if (enemiesNear > 0 && _target != null)
            {
                _move.SetExternalInput(ChooseRetreatDirection(_target.position), true);
                if (!canHeal) Goal = "отрыв";
                return;
            }

            _move.SetExternalInput(Vector3.zero, false);
            Goal = canHeal ? "перевязка" : "заживление";
            return;
        }

        // Раны: вне боя автопилот обрабатывает перебитые конечности, даже при полном HP
        if (Wounds.AnyWound && !_healing.IsChanneling && HostilesWithin(12f) == 0 && _healing.CanStart())
        {
            if (_healing.TryStart(true)) { Goal = "перевязка ран"; return; }
        }

        // Голод: автопилот перекусывает на ходу, пока рядом нет врагов
        _hungerCd -= Time.deltaTime;
        if (_hungerCd <= 0f && Hunger.Hungry && HostilesWithin(20f) == 0)
        {
            _hungerCd = 4f;
            if (Hunger.Instance != null && Hunger.Instance.TryEat(true)) Goal = "перекус";
        }

        // 2) Есть цель — сближаемся и бьём
        if (_target != null)
        {
            Vector3 to = _target.position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            float stopDist = Mathf.Max(1.2f, _combat.AttackRange - 0.25f);

            // Выпад после удара: шаг назад, но лицом к врагу — получаем меньше урона в ответ
            if (_backstepTimer > 0f)
            {
                _backstepTimer -= Time.deltaTime;
                _move.FaceTowards(_target.position);
                _move.SetExternalInput(-to.normalized, false);
                Goal = $"выпад ({_target.name})";
                return;
            }

            Goal = $"бой с {_target.name}{TargetInfo()} ({dist:0} м)";

            if (dist > stopDist)
            {
                _move.SetExternalInput(to.normalized, dist > chargeDistance);
            }
            else
            {
                Transform face = NearestEnemyInRange(_combat.AttackRange * 0.9f);
                if (face == null) face = _target;

                _move.FaceTowards(face.position);
                _move.SetExternalInput(Vector3.zero, false);
                if (_combat.TryAttack(true))
                {
                    // Отшаг только вплотную и не каждый удар: иначе автопилот
                    // почти всё время пятится и выглядит как «ходит задом»
                    _backstepTimer = dist < 1.7f && Random.value < 0.6f ? 0.15f : 0f;
                }
            }
        }
        else
        {
            // 3) Цель не найдена — идём к метке с карты, иначе к точке интереса
            if (Waypoint.Has)
            {
                Waypoint.ClearIfReached(3.5f);
                if (Waypoint.Has)
                {
                    Vector3 toMarker = Waypoint.Position - transform.position;
                    toMarker.y = 0f;
                    _move.SetExternalInput(toMarker.normalized, toMarker.magnitude > 6f);
                    Goal = $"идём к метке ({Waypoint.Distance:0} м, {Waypoint.Compass()})";
                    DetectStuck();
                    return;
                }
            }

            _waypointTimer -= Time.deltaTime;
            if (_waypointTimer <= 0f || Flat(transform.position, _waypoint) < 4f)
                PickWaypoint();

            Vector3 to = _waypoint - transform.position;
            to.y = 0f;
            _move.SetExternalInput(to.normalized, true);
            Goal = "поиск врагов";
        }

        DetectStuck();
    }

    /// <summary>Состояние автопилота в лог (LateUpdate — Goal уже выставлен этим кадром).</summary>
    private void LateUpdate()
    {
        if (!Active || _combat == null || _move == null) return;

        _debugTimer -= Time.deltaTime;
        if (_debugTimer > 0f) return;
        _debugTimer = 3f;

        Vector3 dir = _move.LastMove;
        float dot = dir.sqrMagnitude > 0.0001f ? Vector3.Dot(transform.forward, dir.normalized) : 0f;

        string geom = "";
        if (_target != null)
        {
            Vector3 toTarget = _target.position - transform.position;
            toTarget.y = 0f;
            Vector3 fwd = transform.forward;
            geom = $" | t=({_target.position.x:0.0},{_target.position.z:0.0}) " +
                   $"f=({fwd.x:0.00},{fwd.z:0.00}) to=({toTarget.x:0.00},{toTarget.z:0.00})";
        }

        Debug.Log($"[Auto] цель={Goal}, скорость={_move.LastSpeed:0.0} м/с, курс={dot:0.00}, " +
                  $"hp={_combat.Health:0}/{_combat.MaxHealth:0}{geom}, " +
                  $"разворотов={PlayerController.FaceCalls}");
    }

    /// <summary>
    /// Выбор цели: бандиты дают уровень, поэтому приоритетнее волков.
    /// Из бандитов берём ближних и слабых (score = дистанция + 4×уровень),
    /// на заведомо сильного не лезем.
    /// </summary>
    private void Scan()
    {
        _target = null;

        Transform bestBandit = null, bestWolf = null;
        float bestBanditScore = float.MaxValue, bestWolfScore = float.MaxValue;

        foreach (var bandit in FindObjectsOfType<Bandit>())
        {
            if (bandit.IsDead || !bandit.Hostile) continue;
            if (bandit.Level > GameProgress.PlayerLevel + 1) continue;
            float d = Flat(transform.position, bandit.transform.position);
            if (d > scanRadius) continue;
            float score = d + bandit.Level * 4f;
            if (score < bestBanditScore) { bestBanditScore = score; bestBandit = bandit.transform; }
        }

        foreach (var wolf in FindObjectsOfType<Wolf>())
        {
            if (wolf.IsDead) continue;
            float d = Flat(transform.position, wolf.transform.position);
            if (d > scanRadius) continue;
            if (d < bestWolfScore) { bestWolfScore = d; bestWolf = wolf.transform; }
        }

        // Роботы руин — тоже цель, если не слишком сильны (иначе мимо)
        foreach (var robot in FindObjectsOfType<Robot>())
        {
            if (robot.IsDead) continue;
            if (robot.Level > GameProgress.PlayerLevel + 1) continue;
            float d = Flat(transform.position, robot.transform.position);
            if (d > scanRadius) continue;
            float score = d + robot.Level * 4f;
            if (score < bestBanditScore) { bestBanditScore = score; bestBandit = robot.transform; }
        }

        // Волк берётся, только если бандит совсем далеко
        _target = bestBandit != null && bestBanditScore <= bestWolfScore + 20f ? bestBandit : bestWolf;
    }

    /// <summary>
    /// Направление отхода: перебираем 8 румбов и выбираем тот, что уводит от врага,
    /// но не вниз с обрыва и не на крутой склон (иначе герой убегает в пропасть).
    /// </summary>
    private Vector3 ChooseRetreatDirection(Vector3 threat)
    {
        Vector3 fromThreat = transform.position - threat;
        fromThreat.y = 0f;
        fromThreat = fromThreat.sqrMagnitude > 0.0001f ? fromThreat.normalized : transform.forward;

        Vector3 best = fromThreat;
        float bestScore = float.MinValue;

        for (int i = 0; i < 8; i++)
        {
            float ang = i * 45f * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));

            float score = Vector3.Dot(dir, fromThreat);

            if (_world != null)
            {
                Vector3 probe = transform.position + dir * 7f;
                float ground = _world.GetHeight(probe.x, probe.z);
                float slope = _world.GetSlope(probe.x, probe.z, 1.5f);

                score -= Mathf.Max(0f, transform.position.y - ground) * 0.6f; // вниз — хуже
                score -= Mathf.Max(0f, slope - 0.45f) * 2.5f;                // крутизна — хуже
            }

            if (score > bestScore) { bestScore = score; best = dir; }
        }
        return best;
    }

    /// <summary>Ближайший враг в радиусе (по нему и наносим удар).</summary>
    private Transform NearestEnemyInRange(float radius)
    {
        Transform best = null;
        float bestDist = radius;

        foreach (var bandit in FindObjectsOfType<Bandit>())
        {
            if (bandit.IsDead || !bandit.Hostile) continue;
            if (bandit.Level > GameProgress.PlayerLevel + 1) continue;
            float d = Flat(transform.position, bandit.transform.position);
            if (d < bestDist) { bestDist = d; best = bandit.transform; }
        }
        foreach (var wolf in FindObjectsOfType<Wolf>())
        {
            if (wolf.IsDead) continue;
            float d = Flat(transform.position, wolf.transform.position);
            if (d < bestDist) { bestDist = d; best = wolf.transform; }
        }
        foreach (var robot in FindObjectsOfType<Robot>())
        {
            if (robot.IsDead) continue;
            if (robot.Level > GameProgress.PlayerLevel + 1) continue;
            float d = Flat(transform.position, robot.transform.position);
            if (d < bestDist) { bestDist = d; best = robot.transform; }
        }
        return best;
    }

    /// <summary>Сколько врагов рядом — основа решения «драться или отойти».</summary>
    private int HostilesWithin(float radius)
    {
        int count = 0;
        foreach (var bandit in FindObjectsOfType<Bandit>())
            if (!bandit.IsDead && bandit.Hostile && Flat(transform.position, bandit.transform.position) < radius) count++;
        foreach (var wolf in FindObjectsOfType<Wolf>())
            if (!wolf.IsDead && Flat(transform.position, wolf.transform.position) < radius) count++;
        foreach (var robot in FindObjectsOfType<Robot>())
            if (!robot.IsDead && Flat(transform.position, robot.transform.position) < radius) count++;
        return count;
    }

    /// <summary>Точка интереса в 40–80 м от героя: мир бесконечный, к центру не тянем.</summary>
    private void PickWaypoint()
    {
        _waypointTimer = Random.Range(8f, 14f);
        if (_world == null) { _waypoint = transform.position + Random.insideUnitSphere * 20f; return; }

        float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float dist = Random.Range(40f, 80f);
        _waypoint = transform.position + new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);
        _waypoint.y = _world.GetHeight(_waypoint.x, _waypoint.z);
    }

    /// <summary>
    /// Добыча: автопилот надевает оружие с лучшим уроном в секунду и броню с лучшим
    /// балансом «защита / потеря скорости», чтобы прокачка шла без участия игрока.
    /// </summary>
    private void OptimizeLoadout()
    {
        string bestWeapon = Equipment.WeaponId;
        float bestDps = Dps(Equipment.Weapon);
        foreach (var id in Equipment.OwnedWeapons)
        {
            var weapon = Equipment.FindWeapon(id);
            if (weapon == null) continue;
            float dps = Dps(weapon);
            if (dps > bestDps * 1.02f) { bestDps = dps; bestWeapon = id; }
        }
        if (bestWeapon != Equipment.WeaponId && Equipment.EquipWeapon(bestWeapon))
            ControlsHint.Notice($"Автопилот: взял {Equipment.WeaponName(bestWeapon)}");

        string bestArmor = Equipment.ArmorId;
        float bestScore = ArmorScore(Equipment.Armor);
        foreach (var id in Equipment.OwnedArmors)
        {
            var armor = Equipment.FindArmor(id);
            if (armor == null) continue;
            float score = ArmorScore(armor);
            if (score > bestScore * 1.02f) { bestScore = score; bestArmor = id; }
        }
        if (bestArmor != Equipment.ArmorId && Equipment.EquipArmor(bestArmor))
            ControlsHint.Notice($"Автопилот: надел {Equipment.ArmorName(bestArmor)}");
    }

    private static float Dps(Equipment.WeaponDef weapon) =>
        weapon == null ? 0f : weapon.Damage / Mathf.Max(0.2f, weapon.Cooldown);

    private static float ArmorScore(Equipment.ArmorDef armor) =>
        armor == null ? 0f : armor.Reduction - (armor.CooldownMul - 1f) * 0.6f;

    /// <summary>Залипание: не двигаемся — прыжок и новая точка интереса.</summary>
    private void DetectStuck()
    {
        if (Flat(transform.position, _lastPos) > 0.15f) { _stuckTimer = 0f; _lastPos = transform.position; return; }

        _stuckTimer += Time.deltaTime;
        if (_stuckTimer > 2.5f)
        {
            _stuckTimer = 0f;
            _move.RequestJump();
            PickWaypoint();
            _target = null;
        }
    }

    /// <summary>Уровень и остаток HP цели — чтобы в логе было видно, кого бьём.</summary>
    private string TargetInfo()
    {
        if (_target == null) return "";
        var bandit = _target.GetComponent<Bandit>();
        if (bandit != null) return $" L{bandit.Level} hp{bandit.Health:0}";
        var robot = _target.GetComponent<Robot>();
        if (robot != null) return $" R{robot.Level} hp{robot.Health:0}";
        var wolf = _target.GetComponent<Wolf>();
        if (wolf != null) return $" hp{wolf.Health:0}";
        return "";
    }

    private static bool IsAlive(Transform target)    {
        if (target == null) return false;
        var bandit = target.GetComponent<Bandit>();
        if (bandit != null) return !bandit.IsDead;
        var robot = target.GetComponent<Robot>();
        if (robot != null) return !robot.IsDead;
        var wolf = target.GetComponent<Wolf>();
        if (wolf != null) return !wolf.IsDead;
        return false;
    }

    private void Stop()
    {
        _move?.ClearExternalInput();
        _target = null;
        Goal = "";
    }

    private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
}
