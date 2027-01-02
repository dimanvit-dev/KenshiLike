using System.Collections.Generic;
using UnityEngine;

/// <summary>T-018: роль спутника в строю отряда — позиция следования за героем.</summary>
public enum CompanionRole { Front, Rear, Archer }

/// <summary>T-066: тактические приказы спутникам (Starsector).</summary>
public enum CompanionOrder { Follow, Wait, Attack, Retreat, Cover }

/// <summary>
/// Бандит: процедурный гуманоид (рваная одежда, соломенная шляпа, дубина)
/// с уровнем от 1 до 10; уровень светится над головой (LevelLabel).
/// ИИ как у волков: бродяга -> погоня за игроком (радиус 14 м) -> удар дубиной.
/// Бандит выше уровня игрока убить нельзя (урон блокирует SwordCombat);
/// при смерти вызывается GameProgress.OnBanditKilled() — уровень игрока +1.
/// </summary>
public class Bandit : MonoBehaviour
{
    public int Level { get; set; }
    public bool IsDead { get; private set; }

    /// <summary>Враждебность: нейтральные NPC (охрана торговцев) не преследуют игрока.</summary>
    public bool Hostile { get; private set; } = true;
    public Faction CurrentFaction => _faction;

    /// <summary>
    /// M46: принадлежность NPC для индикации над головой — свои (спутник/конвой) зелёные,
    /// враждебные (Hostile) красные, остальные нейтралы голубые.
    /// </summary>
    public UnitRelation Relation
    {
        get
        {
            if (IsDead) return UnitRelation.Neutral;
            if (_isCompanion || _heroEscort) return UnitRelation.Ally;
            return Hostile ? UnitRelation.Enemy : UnitRelation.Neutral;
        }
    }

    /// <summary>Детерминированный индекс спавна (D-04: сохранение состояния мира).</summary>
    public int SpawnIndex { get; private set; }
    /// <summary>Позиция спавна — стабильный ключ KillRegistry (аудит B-1).</summary>
    public Vector3 SpawnPos => _spawnPos;

    /// <summary>N-1: главарь лагеря — крупнее, HP x1.5, дроп редкого снаряжения.</summary>
    public bool IsBoss => _isBoss;

    /// <summary>B-20: главарь лагеря 3-го тира — уровень +4 (до 15), HP x1.6, знамя за спиной, усиленный лут.</summary>
    public bool IsChieftain => _isChieftain;
    public string ChiefWeaponId => _chiefWeaponId;
    public string ChiefArmorId => _chiefArmorId;

    /// <summary>B-20: новичок деморализованного лагеря — на 20% меньше HP и урона.</summary>
    public bool Demoralized => _demoralized;
    public const float DemoralizedMul = 0.8f;
    public float HealthMax => _healthMax;

    /// <summary>T-102: обезоружен — дерётся кулаками (урон ×0.5) до подбора оружия.</summary>
    public bool IsDisarmed { get; private set; }
    /// <summary>T-102: обезоружить (вызывается из Disarm.DisarmRoll).</summary>
    public void DisarmWeapon()
    {
        if (IsDisarmed || IsDead) return;
        IsDisarmed = true;
        Debug.Log($"[Bandit] обезоружен: ур.{Level}, ({transform.position.x:0}, {transform.position.z:0})");
    }

    // Для бутстрапа: жёстко задать уровень следующему заспавненному бандиту
    // (гарантия слабых бандитов первого уровня на старте).
    private static int _forcedLevel = -1;
    public static void ForceNextLevel(int lvl) { _forcedLevel = lvl; }
    // M40 (T-314): масштаб HP/урона от тира зоны (сбрасывается после спавна)
    private static float _forcedHealthScale = 1f;
    private static float _forcedDamageScale = 1f;
    private float _zoneDamageMul = 1f;
    public static void ForceNextHealthScale(float s) { _forcedHealthScale = Mathf.Clamp(s, 0.5f, 3f); }
    public static void ForceNextDamageScale(float s) { _forcedDamageScale = Mathf.Clamp(s, 0.5f, 3f); }

    // Для бутстрапа: жёстко задать фракцию следующему заспавненному бандиту
    private static Faction? _forcedFaction = null;
    public static void ForceNextFaction(Faction f) { _forcedFaction = f; }

    // N-1: следующий спавн — главарь лагеря (HP x1.5, редкое оружие, крупнее)
    private static bool _forcedBoss;
    public static void ForceNextBoss() { _forcedBoss = true; }
    private bool _isBoss;
    private string _bossWeaponId = "";
    private float _healthMax;

    // B-20: следующий спавн — главарь 3-го тира / ослабленный новичок деморализованного лагеря
    private static bool _forcedChieftain;
    public static void ForceNextChieftain() { _forcedChieftain = true; }
    private static bool _forcedDemoralized;
    public static void ForceNextDemoralized() { _forcedDemoralized = true; }
    private bool _isChieftain;
    private bool _demoralized;
    private string _chiefWeaponId = "", _chiefArmorId = "";

    // B-26: следующий спавн — лучник (для башни)
    private static bool _forcedArcher;
    public static void ForceNextArcher() { _forcedArcher = true; }

    // B-60: копейщик — 15–20% бандитов (кроме лучников и главарей): длинное древко, дальность 2.8 м
    private bool _isSpearman;
    public bool IsSpearman => _isSpearman;
    /// <summary>B-60: дальность удара копейщика по игроку (м).</summary>
    public const float SpearReach = 2.8f;

    // T-010: боевые роли бандитов — щитоносец, двуручник, сержант
    private bool _isShieldbearer;   // щитоносец: HP×1.3, урон×0.8, щит в левой руке, держится группы
    private bool _isTwoHander;      // двуручник: урон×1.4, замах медленнее, двуручный меч
    private bool _isSergeant;       // сержант: знамя, бафф морали союзникам в 15 м, целит в лучников
    public bool IsShieldbearer => _isShieldbearer;
    public bool IsTwoHander => _isTwoHander;
    public bool IsSergeant => _isSergeant;
    private static bool _forcedShieldbearer;
    public static void ForceNextShieldbearer() { _forcedShieldbearer = true; }
    private static bool _forcedTwoHander;
    public static void ForceNextTwoHander() { _forcedTwoHander = true; }
    private static bool _forcedSergeant;
    public static void ForceNextSergeant() { _forcedSergeant = true; }

    // B-70: кулдаун звука FleshHit при получении урона (чтобы не спамить при множественных попаданиях)
    private static float _lastFleshHitSound = -999f;

    // T-011: счётчик блокированных ударов щитоносцев (для теста)
    private int _blocksCount;
    /// <summary>T-011: сколько ударов заблокировал щитоносец (0 — не щитоносец).</summary>
    public int BlocksCount => _blocksCount;

    // B-30: бывший пленник — можно нанять бесплатно, уровень = тир лагеря + 1
    private bool _exPrisoner;
    public bool ExPrisoner => _exPrisoner;
    public void SetExPrisoner(bool on) { _exPrisoner = on; }

    // T-015: именные наёмники с чертами характера — уникальные бойцы с прозвищем, чертой и своей ценой.
    // Храбрец: HP×1.2, не убегает и не паникует. Жадина: дороже найм, но с шансом добыть доп. золото при убийстве.
    // Снайпер: ×1.3 урона на дистанции. Цена найма индивидуальна (NamedPrice) и учитывается при найме по G.
    // T-062: черты есть у всех спутников; добавлены Осторожный (HP×1.15) и Жестокий (×1.15 урона).
    public enum NamedTrait { None, Brave, Greedy, Sniper, Cautious, Cruel }
    private NamedTrait _namedTrait = NamedTrait.None;
    private string _namedTitle = "";   // прозвище/имя именного наёмника
    private int _namedPrice;            // цена найма (0 — не именной наёмник)
    public NamedTrait Trait => _namedTrait;
    public string NamedTitle => _namedTitle;
    public int NamedPrice => _namedPrice;
    public bool IsNamed => _namedTrait != NamedTrait.None;
    /// <summary>T-015: храбрец не убегает (B-66) и не паникует (T-013) — сражается до смерти.</summary>
    public bool BraveImmune => _namedTrait == NamedTrait.Brave;
    // следующий спавн — именной наёмник с указанной чертой (для теста/спавна); читается в Awake (HP×1.2 у храбреца)
    private static NamedTrait _forcedNamedTrait = NamedTrait.None;
    public static void ForceNextNamedTrait(NamedTrait t) { _forcedNamedTrait = t; }
    /// <summary>T-015: задать прозвание и цену найма (вызывается после AddComponent).</summary>
    public void SetNamedMeta(string title, int price) { _namedTitle = title; _namedPrice = price; }
    /// <summary>T-015: русское название черты характера.</summary>
    public static string TraitRus(NamedTrait t)
    {
        switch (t)
        {
            case NamedTrait.Brave: return "храбрец";
            case NamedTrait.Greedy: return "жадина";
            case NamedTrait.Sniper: return "снайпер";
            case NamedTrait.Cautious: return "осторожный";
            case NamedTrait.Cruel: return "жестокий";
            default: return "";
        }
    }

    /// <summary>T-062: случайная черта характера для спутника без черты (вызывается из Companion.Add).</summary>
    public void AssignRandomTrait()
    {
        if (_namedTrait != NamedTrait.None) return;
        _namedTrait = (NamedTrait)Random.Range(1, 6); // 1..5: Brave..Cruel
    }

    // B-31: публичный сеттер уровня (для освобождённого пленника: уровень = тир лагеря + 1)
    public void SetLevel(int level) { Level = level; }

    // B-31: эмуляция нажатия G для найма (для тестов)
    public bool TryRecruitFromKey()
    {
        if (Hostile) return false;
        if (Companion.AliveCount >= 2) return false;
        if (_exPrisoner)
        {
            SetCompanion(true);
            Debug.Log($"[Prisoner] освобождённый пленник нанят бесплатно, уровень={Level}");
            return true;
        }
        // T-015: именной наёмник — своя цена; обычный — 50 золота
        int cost = _namedPrice > 0 ? _namedPrice : 50;
        if (Inventory.Get("золото") >= cost)
        {
            Inventory.Remove("золото", cost);
            SetCompanion(true);
            Debug.Log($"[Recruit] {(IsNamed ? $"{_namedTitle} ({TraitRus(_namedTrait)})" : "наёмник")} нанят, уровень={Level}, -{cost} золота");
            return true;
        }
        return false;
    }

    private enum State { Wander, Chase, Dead }

    private static readonly List<Bandit> _all = new List<Bandit>();

    /// <summary>Все живые и мёртвые бандиты сессии (B-16: набор отрядов без FindObjectsOfType).</summary>
    public static IReadOnlyList<Bandit> All => _all;

    /// <summary>T-017: сколько живых бандитов своей фракции несут факел (для «строй разваливается без факела»).</summary>
    public static int TorchBearersOf(Faction f)
    {
        int n = 0;
        foreach (var b in _all)
            if (b != null && !b.IsDead && b.Hostile && b.CurrentFaction == f && b.HasTorch) n++;
        return n;
    }

    private static readonly Dictionary<Color, Material> _materials = new Dictionary<Color, Material>();

    private static readonly Color[] Rags =
    {
        new Color(0.42f, 0.20f, 0.13f),  // ржавый
        new Color(0.35f, 0.28f, 0.18f),  // коричневый
        new Color(0.24f, 0.23f, 0.20f),  // грязно-серый
        new Color(0.38f, 0.36f, 0.24f),  // пыльная олива
    };
    private static readonly Color Pants = new Color(0.13f, 0.12f, 0.15f);
    private static readonly Color[] Skins =
    {
        new Color(0.78f, 0.58f, 0.45f),  // смуглый
        new Color(0.87f, 0.68f, 0.55f),  // светлый
        new Color(0.55f, 0.40f, 0.30f),  // тёмный
    };
    private static readonly Color Straw = new Color(0.70f, 0.60f, 0.36f);
    private static readonly Color Wood  = new Color(0.40f, 0.28f, 0.17f);
    private static readonly Color Hair  = new Color(0.09f, 0.08f, 0.07f);

    private State _state = State.Wander;
    private Vector3 _spawnPos;
    private WorldGenerator _world;
    private Transform _player;
    private SwordCombat _playerCombat;

    private float _health;
    private float _attackCooldown;
    private float _nextBleedT = -1f;  // B-75: время следующего «капания крови» (-1 — не капает/сброс)
    private static int _bleedIdSeq;   // B-75: счётчик детерминированных ID (GetInstanceID устарел в Unity 6)
    private int _bleedId;             // B-75: уникальный ID бандита (фаза/интервал кровотечения, ключ бюджета)
    private float _lastDamageTime;    // B-78: время последнего урона (regen спутника: 5 с задержки)

    // T-016: ранения частей тела врагов — попадания в руку/ногу снижают урон/скорость; сильная рана → кровотечение.
    private int _armSev;   // рука: 0-2 (severity); урон бандита ×WoundDmgMul
    private int _legSev;   // нога: 0-2; скорость бандита ×WoundMoveMul
    private float _nextBleedWoundT = -1f; // T-016: время следующего тика кровотечения от сильной раны (-1 — нет)
    private float _bleedWoundUntil;        // T-016: время окончания кровотечения от сильной раны
    public int ArmSev => _armSev;
    public int LegSev => _legSev;
    /// <summary>T-016: множитель урона бандита от ран руки: 1 → 0.78 (sev1) → 0.58 (sev2).</summary>
    public float WoundDmgMul => _armSev <= 0 ? 1f : (_armSev == 1 ? 0.78f : 0.58f);
    /// <summary>T-016: множитель скорости бандита от раны ноги: 1 → 0.62 (sev1) → 0.38 (sev2).</summary>
    public float WoundMoveMul => _legSev <= 0 ? 1f : (_legSev == 1 ? 0.62f : 0.38f);
    /// <summary>T-016: детерминированная установка ранений частей тела (для теста -bodywoundtest).</summary>
    public void DebugSetWounds(int arm, int leg)
    {
        _armSev = Mathf.Clamp(arm, 0, 2);
        _legSev = Mathf.Clamp(leg, 0, 2);
        if (_armSev >= 2 || _legSev >= 2)
        {
            _bleedWoundUntil = Time.time + 8f;
            if (_nextBleedWoundT < 0f) _nextBleedWoundT = Time.time + 1f;
        }
        else
        {
            _nextBleedWoundT = -1f;
            _bleedWoundUntil = 0f;
        }
    }

    /// <summary>B-75: уникальный ID этого бандита — ключ бюджета кровотечения; для самопроверок.</summary>
    public int BleedId => _bleedId;
    private float _fleeUntil;         // B-66: время, до которого раненый бандит убегает от героя
    private float _fleeCooldownUntil; // B-66: время, до которого новый побег запрещён (кулдаун 30 с после побега)
    private float _wanderTimer;
    private Vector3 _wanderTarget;
    private float _legPhase;
    private float _yaw;
    private float _deathT = -1f;
    private CorpseLoot _corpse;   // B-17: труп с лутом (null — тело исчезает, как раньше)
    private float _swingT = -1f;
    // B-72: фазы замаха — замах (подъём руки) → проход (удар) → возврат.
    // _swingPending: удар ещё не нанесён (ждёт фазы прохода); _swingTargetBandit: цель замаха (null — игрок).
    private bool _swingPending;
    private Bandit _swingTargetBandit;
    private float _swingDur = 0.45f;      // длительность замаха (0.45 обычный / 0.55 копейщик/главарь)
    private float _swingHitAt = 0.18f;   // момент перехода в фазу прохода (0.18 / 0.24)
    private float _stagger;
    private string _weaponName;
    private float _weaponMul = 1f;   // множитель урона от оружия
    private Vector3 _home = new Vector3(0f, 0f, 99999f);
    private float _homeRadius = 0f;
    private Vector3? _forcedTarget;   // B-3: караванная цель (менеджер Caravan ведёт группу)

    // B-16: налёт — отряд идёт кучно к чужому лагерю; в бою работает обычный ИИ (AcquireTarget)
    private RaidSquad _raid;
    private const float RaidSpread = 6f;   // радиус сбора отряда
    private const float RaidSpeed = 3.1f;  // походный ход отряда

    // N-2: патруль фракции — кольцо [_patrolMinR, _patrolMaxR] вокруг лагеря
    private Vector3 _patrolCenter = new Vector3(0f, 0f, 99999f);
    private float _patrolMinR;
    private float _patrolMaxR;
    private float _patrolAngle;
    private Faction _faction;
    private Bandit _targetBandit;   // чужак-фракционер, с которым идёт драка
    private float _retargetTimer;   // как часто пересматривается цель

    // B-8: лучник — держит дистанцию 7-16 м, стреляет раз в 2.2-3 с
    private bool _isArcher;
    /// <summary>T-010: является ли бандит лучником (для приоритета целей сержанта).</summary>
    public bool IsArcher => _isArcher;
    private float _shootCooldown;

    // B-21: интерес к лежащему/мёртвому герою — цель сбрасывается, после подъёма фора 12 с
    private static bool _wasDowned;
    private static float _graceUntil;

    // B-73: тревога лагеря — время последнего оповещения (кулдаун 5 с на бандита), защита от спама
    private float _lastAlarmAlert = -999f;

    // B-12: спутник — следует за игроком, бьёт его врагов, не атакует игрока
    private bool _isCompanion;
    private bool _waitOrder; // B-48: приказ «ждать здесь» / «следовать»
    private CompanionRole _role = CompanionRole.Front; // T-018: роль спутника в строю (фронт/тыл/стрелок)
    private CompanionOrder _order = CompanionOrder.Follow; // T-066: тактический приказ
    private Transform _playerTransform;
    private bool _heroEscort; // T-005: наёмный боец конвоя перехода — та же логика сопровождения, что у спутника
    private bool _surrendered; // T-006: сдавшийся бандит — стоит, не воюет; G в 3 м — связать

    private readonly Transform[] _hipPivots = new Transform[2];
    private readonly Transform[] _armPivots = new Transform[2];
    // M42: полноценный шарнирный риг — колени, стопы, локти, торс, голова
    private readonly Transform[] _kneePivots = new Transform[2];
    private readonly Transform[] _footPivots = new Transform[2];
    private readonly Transform[] _elbowPivots = new Transform[2];
    private Transform _torsoPivot, _headPivot;
    private float _animTime, _idleSeed;

    private void Awake()
    {
        SpawnIndex = KillRegistry.NextIndex("bandit");
        _bleedId = ++_bleedIdSeq; // B-75: детерминированный ID (замена устаревшему GetInstanceID)
        _spawnPos = transform.position; // аудит B-1: ключ KillRegistry = тип + позиция спавна
        Level = _forcedLevel > 0 ? _forcedLevel : Random.Range(1, 11); // 1..10
        _forcedLevel = -1;
        if (_forcedBoss) { _forcedBoss = false; _isBoss = true; }   // N-1: главарь
        if (_forcedChieftain) { _forcedChieftain = false; _isChieftain = true; _isBoss = true; } // B-20: главарь 3-го тира
        if (_isBoss) ChiefStyles.Assign(this); // T-082: уникальный стиль главаря (щит/яд/парные клинки/двуруки/цитель)
        _demoralized = _forcedDemoralized;
        _forcedDemoralized = false;
        if (_forcedArcher) { _forcedArcher = false; _isArcher = true; } // B-26: лучник для башни
        // B-60: 15–20% бандитов — копейщики (кроме лучников и главарей); детерминированно от уровня
        // Уровни 5, 9 из 10 = 20% (в тесте из 30 бандитов ожидаем 4-7 копейщиков с учётом случайности)
        _isSpearman = !_isArcher && !_isBoss && (Level == 5 || Level == 9);
        // T-010: боевые роли — щитоносец/двуручник/сержант (кроме лучников и главарей).
        // Детерминированно от уровня: 3, 7 — щитоносец; 4, 8 — двуручник; 6 — сержант (20% каждой из 10 уровней ≈ 2 на 10 бандитов)
        _isShieldbearer = !_isArcher && !_isBoss && !_isSpearman && (Level == 3 || Level == 7);
        _isTwoHander = !_isArcher && !_isBoss && !_isSpearman && (Level == 4 || Level == 8);
        _isSergeant = !_isArcher && !_isBoss && !_isSpearman && Level == 6;
        if (_forcedShieldbearer) { _forcedShieldbearer = false; _isShieldbearer = true; }
        if (_forcedTwoHander) { _forcedTwoHander = false; _isTwoHander = true; }
        if (_forcedSergeant) { _forcedSergeant = false; _isSergeant = true; }
        if (_forcedNamedTrait != NamedTrait.None) { _namedTrait = _forcedNamedTrait; _forcedNamedTrait = NamedTrait.None; } // T-015
        _bossWeaponId = Level >= 7 ? "naginata" : Level >= 4 ? "katana" : "wakizashi";
        float hpMul = _isChieftain ? 1.6f : (_isBoss ? 1.5f : 1f);
        if (_isShieldbearer) hpMul *= 1.3f; // T-010: щитоносец живуче
        if (_namedTrait == NamedTrait.Brave) hpMul *= 1.2f; // T-015: храбрец живуче
        if (_namedTrait == NamedTrait.Cautious) hpMul *= 1.15f; // T-062: осторожный воюет бережливо
        if (_demoralized) hpMul *= DemoralizedMul;
        _healthMax = (40f + 20f * Level) * hpMul * _forcedHealthScale;
        _zoneDamageMul = _forcedDamageScale;
        _forcedHealthScale = 1f;
        _forcedDamageScale = 1f;

        // B-20: лут главаря — редкое оружие и броня каталога Equipment по его уровню
        if (_isChieftain)
        {
            _chiefWeaponId = Level >= 12 ? "hammer" : Level >= 9 ? "naginata" : "katana";
            _chiefArmorId = Level >= 12 ? "plate" : Level >= 9 ? "lacquer" : "scale";
        }
        _health = _healthMax;
        _all.Add(this);
        _faction = _forcedFaction ?? Factions.Random();
        _forcedFaction = null;
        _yaw = Random.Range(0f, 360f);
        Build();
    }

    private void OnDestroy() { _all.Remove(this); }

    /// <summary>Привязка к лагерю: бродячий режим не уходит дальше радиуса от центра.</summary>
    public void SetHome(Vector3 center, float radius)
    {
        _home = center;
        _homeRadius = radius;
    }

    /// <summary>Задать фракцию (для нейтральных NPC; вызывается сразу после AddComponent).</summary>
    public void SetFaction(Faction f) { _faction = f; }

    /// <summary>Враждебность: нейтральные не преследуют и не атакуют игрока.</summary>
    public void SetHostile(bool hostile) { Hostile = hostile; }

    /// <summary>B-3: принудительная точка маршрута (караваны); null — свободный бродячий режим.</summary>
    public void SetForcedTarget(Vector3? pos) { _forcedTarget = pos; }

    /// <summary>B-3/B-19: занят ли бандит принудительной точкой (караван, пост у костра).</summary>
    public bool HasForcedTarget => _forcedTarget.HasValue;

    /// <summary>B-66: убегает ли раненый бандит (побег 12 с при HP &lt; 18%); для -banditfleettest.</summary>
    public bool IsFleeing => Time.time < _fleeUntil;

    /// <summary>T-003: метка турнира — если true, при смерти игроку даётся награда турнира.</summary>
    public bool TournamentTag { get; set; }

    /// <summary>T-004: включить/выключить подавленность (мораль спутника &lt; 50 — боевые качества ×0.8).</summary>
    public void SetDemoralized(bool on) { _demoralized = on; }

    /// <summary>B-16: ведёт ли бандит отряд налёта (RaidManager).</summary>
    public bool IsRaider => _raid != null;

    /// <summary>B-16: дерётся ли бандит сейчас с чужим фракционером.</summary>
    public bool FightingBandit => _targetBandit != null;

    /// <summary>B-21: преследует ли бандит игрока (для самопроверки -kotest).</summary>
    public bool IsChasingPlayer => _state == State.Chase && _targetBandit == null && Hostile;

    /// <summary>B-16: поставить бойца в отряд налёта (null — снять режим, вернуться к обычной жизни).</summary>
    public void SetRaid(RaidSquad squad) { _raid = squad; }

    // B-19: факел в левой руке (ночью — у патрульных и охраны лагеря)
    private Torch _torch;

    /// <summary>B-19: левая кисть (локоть) — сюда встаёт факел; в правой руке оружие.</summary>
    public Transform LeftHand => _armPivots[1] != null && _armPivots[1].childCount > 1 ? _armPivots[1].GetChild(1) : null;

    public bool HasTorch => _torch != null;

    /// <summary>B-19: зажечь (потушить) факел; свет включается бюджетом Torch.BudgetTick.
    /// B-80: при гашении ссылка сбрасывается — HasTorch становится false (утро у стражи городов).</summary>
    public void SetTorch(bool on)
    {
        if (!on)
        {
            if (_torch != null) { _torch.SetLit(false); _torch = null; }
            return;
        }
        if (_torch == null) _torch = Torch.Attach(this);
        if (_torch != null) _torch.SetLit(true);
    }

    /// <summary>Центр «дома»/лагеря (B-4: респавн считает бандитов лагеря).</summary>
    public Vector3 Home => _home;

    /// <summary>N-2: патрульный режим — бандит обходит кольцо [minR, maxR] вокруг лагеря и не уезжает дальше.</summary>
    public void SetPatrol(Vector3 center, float minR, float maxR)
    {
        _patrolCenter = center;
        _patrolMinR = minR;
        _patrolMaxR = maxR;
        _patrolAngle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
    }

    /// <summary>B-8: сделать лучником (визуал: лук в руке, ИИ: держит дистанцию 7-16 м).</summary>
    public void SetArcher(bool archer)
    {
        _isArcher = archer;
        if (archer) { _isSpearman = false; BuildBow(); } // B-60: лучник не копейщик
    }

    /// <summary>B-12: сделать спутником игрока (никогда не атакует игрока, следует за ним, бьёт его врагов).</summary>
    public bool IsCompanion => _isCompanion;

    /// <summary>B-48: приказ спутнику «ждать здесь» / «следовать».</summary>
    public bool WaitOrder => _waitOrder;
    public void ToggleWaitOrder()
    {
        if (!_isCompanion) return;
        _waitOrder = !_waitOrder;
        string msg = _waitOrder ? $"ждать здесь ({transform.position.x:0},{transform.position.z:0})" : "следовать";
        ControlsHint.Notice($"[Companion] приказ: {msg}");
        Debug.Log($"[Companion] приказ: {msg}");
    }

    /// <summary>T-018: роль спутника в строю отряда (фронт/тыл/стрелок).</summary>
    public CompanionRole Role => _role;
    /// <summary>T-066: тактический приказ спутнику.</summary>
    public CompanionOrder Order => _order;
    /// <summary>T-018: назначить роль спутнику (влияет на позицию следования за героем).</summary>
    public void SetRole(CompanionRole role)
    {
        if (!_isCompanion) return;
        _role = role;
        string msg = role == CompanionRole.Front ? "фронт" : (role == CompanionRole.Rear ? "тыл" : "стрелок");
        ControlsHint.Notice($"[Companion] роль: {msg}");
        Debug.Log($"[Companion] роль спутника: {msg}");
    }

    /// <summary>T-066: тактический приказ спутнику (следовать/ждать/атаковать/отступить/прикрывать).</summary>
    public void SetOrder(CompanionOrder order)
    {
        if (!_isCompanion) return;
        _order = order;
        _waitOrder = order == CompanionOrder.Wait; // синхронизация со старым приказом
        string msg = OrderRus(order);
        ControlsHint.Notice($"[Companion] приказ: {msg}");
        Debug.Log($"[Companion] тактический приказ: {msg}");
    }

    /// <summary>T-066: русское название приказа.</summary>
    public static string OrderRus(CompanionOrder order)
    {
        switch (order)
        {
            case CompanionOrder.Wait: return "ждать здесь";
            case CompanionOrder.Attack: return "атаковать цель";
            case CompanionOrder.Retreat: return "отступить к герою";
            case CompanionOrder.Cover: return "прикрывать героя";
            default: return "следовать";
        }
    }

    // M25 (Agent A): «дикий» — заспавнен SpawnDirector для плотности населения; только таких
    // и можно выгружать вдали (> 260 м). Караваны, охрана лагерей/POI, пленники, спутники и
    // охотники за головами не «дикие» и вдали не исчезают.
    private bool _wild;
    public bool IsWild => _wild;
    public void SetWild(bool on) { _wild = on; }

    /// <summary>B-12: сделать спутником (найм за золото; вызывается после AddComponent).</summary>
    public void SetCompanion(bool on)
    {
        _isCompanion = on;
        if (on)
        {
            // Найти игрока и привязаться к нему
            var player = GameObject.Find("Player");
            if (player != null) _playerTransform = player.transform;
            
            // Зарегистрировать в списке спутников
            Companion.Add(this);
            
            // Спутник не враждебен игроку
            SetHostile(false);
        }
        else
        {
            Companion.Remove(this);
            _playerTransform = null;
        }
    }

    /// <summary>T-005: является ли бандит наёмным бойцом конвоя перехода героя.</summary>
    public bool IsHeroEscort => _heroEscort;

    /// <summary>T-006: сдался ли бандит (капитуляция раненого, HP &lt; 12%).</summary>
    public bool HasSurrendered => _surrendered;

    /// <summary>
    /// T-005: включить/выключить сопровождение героя (конвой перехода). Включено — та же
    /// логика, что у спутника (следует за игроком, бьёт его врагов); выключено — обычный AI.
    /// </summary>
    public void SetHeroEscort(bool on)
    {
        _heroEscort = on;
        if (on)
        {
            var player = GameObject.Find("Player");
            if (player != null) _playerTransform = player.transform;
            SetHostile(false); // конвой не враждебен игроку
        }
        else
        {
            _playerTransform = null; // расформирование — обычный нейтральный бродячий режим
        }
    }

    /// <summary>
    /// T-006: связать сдавшегося бандита — «связанный бандит» в инвентаре, объект уничтожен
    /// (не смерть: лут/счётчик убийств не начисляются). Публичный — вызов из -surrendertest.
    /// </summary>
    public void TieUp()
    {
        Inventory.Add(TiedBanditTrade.ItemName, 1);
        ControlsHint.Notice("Бандит связан! Сдайте страже или караванщику за награду");
        GameAudio.PlayAt(transform.position, GameAudio.Hit, 0.5f, 1.0f);
        Debug.Log($"[T-006] бандит связан: ур.{Level}, связанных={Inventory.Get(TiedBanditTrade.ItemName)}");
        Destroy(gameObject);
    }

    private static Material Mat(Color c)
    {
        Material m;
        if (!_materials.TryGetValue(c, out m))
        {
            // Одежда/кожа бандита: растровая текстура, тонируется цветом
            m = GameShaders.CreateCharacterMaterial(c, 0.25f);
            _materials[c] = m;
        }
        return m;
    }

    private static readonly Dictionary<Color, Material> _metalMats = new Dictionary<Color, Material>();
    private static readonly Dictionary<Color, Material> _skinMats = new Dictionary<Color, Material>();

    private static Material MetalMat(Color c)
    {
        Material m;
        if (!_metalMats.TryGetValue(c, out m))
        {
            m = GameShaders.CreateCharacterMaterial(c, 1f);
            _metalMats[c] = m;
        }
        return m;
    }

    private static Material SkinMat(Color c)
    {
        Material m;
        if (!_skinMats.TryGetValue(c, out m))
        {
            m = GameShaders.CreateCharacterMaterial(c, 0.5f);
            _skinMats[c] = m;
        }
        return m;
    }

    private GameObject Part(string name, Transform parent, Vector3 pos, Vector3 scale, PrimitiveType type, Color color, Quaternion rot = default)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        var mf = go.GetComponent<MeshFilter>();
        GameShaders.EnsureWhiteVertexColors(mf.sharedMesh);
        go.GetComponent<MeshRenderer>().sharedMaterial = Mat(color);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localRotation = rot;
        return go;
    }

    private GameObject Empty(string name, Transform parent, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        return go;
    }

    /// <summary>Сегмент конечности (капсула), висящий от pivot-а вниз на length.</summary>
    private GameObject Limb(string name, Transform parent, float length, float radius, Color color)
    {
        return Part(name, parent, new Vector3(0f, -length * 0.5f, 0f),
                    new Vector3(radius * 2f, length * 0.5f, radius * 2f),
                    PrimitiveType.Capsule, color);
    }

    private void Build()
    {
        Faction fac = _faction;
        float hm, bm;
        Factions.Proportions(fac, out hm, out bm);

        // Палитра: пустынники — разнообразные лохмотья; Шек/Хиверы — цвета фракции
        Color rag, skin;
        if (fac == Faction.Dustmen)
        {
            rag = Rags[Random.Range(0, Rags.Length)];
            skin = Skins[Random.Range(0, Skins.Length)];
        }
        else
        {
            rag = Factions.Cloth(fac);
            skin = Factions.Skin(fac);
        }

        // Тело — отдельный масштабируемый родитель: пропорции фракции (рост/телосложение).
        // Подписи уровня/здоровья живут вне его — остаются читаемыми.
        var bodyGo = new GameObject("Body");
        bodyGo.transform.SetParent(transform, false);
        bodyGo.transform.localScale = new Vector3(bm, hm, bm);
        var root = bodyGo.transform;
        _idleSeed = SpawnIndex * 1.37f;   // детерминированная фаза дыхания/покачивания без UnityEngine.Random
        _torsoPivot = Empty("TorsoPivot", root, new Vector3(0f, 0.90f, 0f)).transform;

        // Корпус: нагрудник + obi + ремень + шарф
        Part("Chest", root, new Vector3(0f, 1.15f, 0f), new Vector3(0.36f, 0.46f, 0.22f), PrimitiveType.Cube, rag);
        Part("Obi", root, new Vector3(0f, 0.90f, 0f), new Vector3(0.38f, 0.10f, 0.24f), PrimitiveType.Cube, new Color(rag.r * 0.6f, rag.g * 0.6f, rag.b * 0.6f));
        Part("Belt", root, new Vector3(0f, 0.98f, 0f), new Vector3(0.39f, 0.06f, 0.25f), PrimitiveType.Cube, new Color(0.1f, 0.08f, 0.06f));
        Part("Scarf", root, new Vector3(0f, 1.44f, 0f), new Vector3(0.26f, 0.09f, 0.26f), PrimitiveType.Cube, new Color(rag.r * 0.7f, rag.g * 0.7f, rag.b * 0.7f));

        // Голова + волосы; головной убор разнообразен: каса-шляпа / капюшон / лысый
        int headStart = root.childCount;   // M42: с этого места — всё, что относится к голове
        Part("Head", root, new Vector3(0f, 1.62f, 0f), new Vector3(0.20f, 0.22f, 0.20f), PrimitiveType.Sphere, skin)
            .GetComponent<MeshRenderer>().sharedMaterial = SkinMat(skin);
        if (Random.value < 0.4f)
            Part("Mask", root, new Vector3(0f, 1.62f, 0f), new Vector3(0.22f, 0.08f, 0.22f), PrimitiveType.Cube, Hair);
        Part("Hair", root, new Vector3(0f, 1.70f, 0f), new Vector3(0.21f, 0.10f, 0.21f), PrimitiveType.Sphere, Hair);

        // Головной убор и особые приметы зависят от фракции
        if (fac == Faction.Shek)
        {
            // Шек: хитиновый гребень, мандибулы, усики, хитиновые наплечники
            Part("CarapaceRidge", root, new Vector3(0f, 1.76f, 0f), new Vector3(0.15f, 0.09f, 0.26f), PrimitiveType.Cube, Factions.Accent(fac) * 0.7f);
            Part("MandibleL", root, new Vector3(0.055f, 1.55f, 0.10f), new Vector3(0.05f, 0.16f, 0.05f), PrimitiveType.Capsule, Hair, Quaternion.Euler(35f, 0f, -12f));
            Part("MandibleR", root, new Vector3(-0.055f, 1.55f, 0.10f), new Vector3(0.05f, 0.16f, 0.05f), PrimitiveType.Capsule, Hair, Quaternion.Euler(35f, 0f, 12f));
            Part("AntennaL", root, new Vector3(0.07f, 1.90f, -0.02f), new Vector3(0.03f, 0.24f, 0.03f), PrimitiveType.Capsule, Hair, Quaternion.Euler(-10f, 0f, -18f));
            Part("AntennaR", root, new Vector3(-0.07f, 1.90f, -0.02f), new Vector3(0.03f, 0.24f, 0.03f), PrimitiveType.Capsule, Hair, Quaternion.Euler(-10f, 0f, 18f));
            Part("CarapaceShoulderL", root, new Vector3(0.26f, 1.42f, 0f), new Vector3(0.16f, 0.10f, 0.22f), PrimitiveType.Cube, Factions.Accent(fac) * 0.6f);
            Part("CarapaceShoulderR", root, new Vector3(-0.26f, 1.42f, 0f), new Vector3(0.16f, 0.10f, 0.22f), PrimitiveType.Cube, Factions.Accent(fac) * 0.6f);
        }
        else if (fac == Faction.Hivers)
        {
            // Хиверы: высокая маска + обтягивающий капор
            var mask = new GameObject("TallMask");
            mask.transform.SetParent(root, false);
            mask.transform.localPosition = new Vector3(0f, 1.60f, 0f);
            mask.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(8, 0.14f, 0.10f, 0.46f, 1);
            mask.AddComponent<MeshRenderer>().sharedMaterial = Mat(Factions.ClothDark(fac));
            Part("HiverCapor", root, new Vector3(0f, 1.82f, 0f), new Vector3(0.20f, 0.08f, 0.20f), PrimitiveType.Sphere, Factions.Accent(fac) * 0.5f);
        }
        else
        {
            // Пустынники: каса-шляпа / капюшон / лысый
            float headgear = Random.value;
            if (headgear < 0.42f)
            {
                var hat = new GameObject("Kasa");
                hat.transform.SetParent(root, false);
                hat.transform.localPosition = new Vector3(0f, 1.76f, 0f);
                hat.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(12, 0.30f, 0.04f, 0.10f, 1);
                hat.AddComponent<MeshRenderer>().sharedMaterial = Mat(Straw);
            }
            else if (headgear < 0.72f)
            {
                var hood = new GameObject("Hood");
                hood.transform.SetParent(root, false);
                hood.transform.localPosition = new Vector3(0f, 1.48f, 0f);
                hood.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(8, 0.17f, 0.10f, 0.32f, 1);
                hood.AddComponent<MeshRenderer>().sharedMaterial = Mat(rag * 0.75f);
            }
        }

        // M42: голова на отдельном пивоте в шее — кивок, стабилизация при беге, оглядывание в покое
        {
            int headCount = root.childCount - headStart;
            var headKids = new List<Transform>(headCount);
            for (int c = 0; c < headCount; c++) headKids.Add(root.GetChild(headStart + c));
            _headPivot = Empty("HeadPivot", root, new Vector3(0f, 1.50f, 0f)).transform;
            foreach (var hk in headKids) hk.SetParent(_headPivot, true);
        }

        // Броня зависит от уровня: сильные бандиты бронированнее (разнообразие толпы)
        if (Level >= 5)
        {
            Color armor = Factions.Accent(fac) * 0.8f;
            Part("ChestArmor", root, new Vector3(0f, 1.16f, 0f), new Vector3(0.42f, 0.34f, 0.27f), PrimitiveType.Cube, armor)
                .GetComponent<MeshRenderer>().sharedMaterial = MetalMat(armor);
            Part("PauldronL", root, new Vector3(0.27f, 1.44f, 0f), new Vector3(0.15f, 0.09f, 0.21f), PrimitiveType.Cube, armor)
                .GetComponent<MeshRenderer>().sharedMaterial = MetalMat(armor);
            Part("PauldronR", root, new Vector3(-0.27f, 1.44f, 0f), new Vector3(0.15f, 0.09f, 0.21f), PrimitiveType.Cube, armor)
                .GetComponent<MeshRenderer>().sharedMaterial = MetalMat(armor);
        }

        // B-20: знамя за спиной главаря лагеря 3-го тира
        if (_isChieftain) BuildBanner(root, Factions.Accent(fac));
        // T-010: сержант — знамя фракции (компактное, за спиной)
        if (_isSergeant && !_isChieftain) BuildSergeantBanner(root, Factions.Accent(fac));

        // Светящийся уровень + полоска здоровья над головой (вне масштабированного тела)
        float labelY = 2.10f * hm;
        var labelGo = new GameObject("LevelLabel");
        labelGo.transform.SetParent(transform, false);
        labelGo.transform.localPosition = new Vector3(0f, labelY, 0f);
        var levelLabel = labelGo.AddComponent<LevelLabel>();
        levelLabel.SetLevel(Level);
        levelLabel.SetRelationProvider(() => Relation);   // M46: цвет цифр по принадлежности

        var hbGo = new GameObject("HealthBar");
        hbGo.transform.SetParent(transform, false);
        hbGo.transform.localPosition = new Vector3(0f, labelY + 0.38f, 0f);
        var hb = hbGo.AddComponent<HealthBar>();
        hb.Init(_healthMax, () => Health);
        hb.SetRelationProvider(() => Relation);           // M46: цвет полоски и маркера по принадлежности

        // Руки: плечо -> локоть -> кисть; в правой — дубина
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? 0.24f : -0.24f;
            var shoulder = Empty("Shoulder" + i, root, new Vector3(x, 1.38f, 0f)).transform;
            _armPivots[i] = shoulder;

            Limb("UpperArm" + i, shoulder, 0.28f, 0.05f, rag);
            var elbow = Empty("Elbow" + i, shoulder, new Vector3(0f, -0.28f, 0f)).transform;
            _elbowPivots[i] = elbow;
            Limb("Forearm" + i, elbow, 0.26f, 0.045f, rag);
            // M42: обмотка предплечья — плотнее силуэт руки
            Part("Bracer" + i, elbow, new Vector3(0f, -0.14f, 0f), new Vector3(0.105f, 0.16f, 0.105f), PrimitiveType.Capsule,
                 new Color(rag.r * 0.7f, rag.g * 0.7f, rag.b * 0.7f));
            Part("Hand" + i, elbow, new Vector3(0f, -0.27f, 0f), new Vector3(0.07f, 0.08f, 0.06f), PrimitiveType.Cube, skin)
                .GetComponent<MeshRenderer>().sharedMaterial = SkinMat(skin);

            if (i == 0) // оружие в правой руке (правая = +X): дубина / посох / катана
            {
                var weapon = new GameObject("Weapon");
                weapon.transform.SetParent(elbow, false);
                weapon.transform.localPosition = new Vector3(0f, -0.27f, 0.02f);
                weapon.transform.localRotation = Quaternion.Euler(95f, 0f, 0f);

                // Оружие бандита зависит от уровня: слабее — дубина/посох, сильнее — топор/копьё/катана
                float roll = Random.value;
                float tierT = Mathf.Clamp01((Level - 1) / 9f);
                float pick = roll * (0.35f + 0.65f * tierT); // сильные чаще получают хорошее оружие
                _weaponName = "дубина";
                _weaponMul = 1f;
                if (_isSpearman) // B-60: копейщик — длинное древко 1.5–1.8 м, урон ×0.9
                {
                    _weaponName = "копьё";
                    _weaponMul = 0.9f;
                    float shaftLen = Random.Range(1.5f, 1.8f);
                    weapon.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(6, 0.025f, 0.025f, shaftLen, 1);
                    weapon.AddComponent<MeshRenderer>().sharedMaterial = Mat(Wood);
                    var tip = new GameObject("SpearTip");
                    tip.transform.SetParent(weapon.transform, false);
                    tip.transform.localPosition = new Vector3(0f, -shaftLen * 0.5f + 0.1f, 0f);
                    tip.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(6, 0.045f, 0.005f, 0.18f, 1);
                    tip.AddComponent<MeshRenderer>().sharedMaterial = MetalMat(new Color(0.62f, 0.64f, 0.68f));
                }
                else if (_isBoss) // N-1: оружие главаря — длинное древко, сталь и золото
                {
                    _weaponName = _bossWeaponId;
                    _weaponMul = 1.6f;
                    weapon.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(8, 0.035f, 0.02f, 1.9f, 1);
                    weapon.AddComponent<MeshRenderer>().sharedMaterial = Mat(new Color(0.30f, 0.26f, 0.18f));
                    var bb = new GameObject("BossBlade");
                    bb.transform.SetParent(weapon.transform, false);
                    bb.transform.localPosition = new Vector3(0f, -1.1f, 0f);
                    bb.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(8, 0.03f, 0.012f, 0.8f, 1);
                    bb.AddComponent<MeshRenderer>().sharedMaterial = MetalMat(new Color(0.66f, 0.68f, 0.72f));
                    var bh = new GameObject("BossHilt");
                    bh.transform.SetParent(weapon.transform, false);
                    bh.transform.localPosition = new Vector3(0f, -0.3f, 0f);
                    bh.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(6, 0.045f, 0.04f, 0.3f, 1);
                    bh.AddComponent<MeshRenderer>().sharedMaterial = MetalMat(new Color(0.85f, 0.68f, 0.22f));
                }
                else if (pick < 0.30f) // дубина
                {
                    _weaponName = "дубина";
                    weapon.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(6, 0.055f, 0.035f, 0.55f, 1);
                    weapon.AddComponent<MeshRenderer>().sharedMaterial = Mat(Wood);
                }
                else if (pick < 0.55f) // посох
                {
                    _weaponName = "посох";
                    _weaponMul = 0.9f;
                    weapon.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(6, 0.03f, 0.03f, 1.1f, 1);
                    weapon.AddComponent<MeshRenderer>().sharedMaterial = Mat(new Color(0.5f, 0.38f, 0.22f));
                }
                else if (pick < 0.72f) // топор
                {
                    _weaponName = "топор";
                    _weaponMul = 1.25f;
                    var shaft = new GameObject("AxeShaft");
                    shaft.transform.SetParent(weapon.transform, false);
                    shaft.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(6, 0.03f, 0.028f, 0.8f, 1);
                    shaft.AddComponent<MeshRenderer>().sharedMaterial = Mat(Wood);
                    var head = new GameObject("AxeHead");
                    head.transform.SetParent(weapon.transform, false);
                    head.transform.localPosition = new Vector3(0f, -0.34f, 0.06f);
                    head.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
                    head.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
                    head.AddComponent<MeshRenderer>().sharedMaterial = MetalMat(new Color(0.55f, 0.56f, 0.58f));
                    head.transform.localScale = new Vector3(0.16f, 0.20f, 0.05f);
                }
                else if (pick < 0.88f) // копьё
                {
                    _weaponName = "копьё";
                    _weaponMul = 1.1f;
                    weapon.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(6, 0.025f, 0.025f, 1.6f, 1);
                    weapon.AddComponent<MeshRenderer>().sharedMaterial = Mat(Wood);
                    var tip = new GameObject("SpearTip");
                    tip.transform.SetParent(weapon.transform, false);
                    tip.transform.localPosition = new Vector3(0f, -0.85f, 0f);
                    tip.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(6, 0.045f, 0.005f, 0.18f, 1);
                    tip.AddComponent<MeshRenderer>().sharedMaterial = MetalMat(new Color(0.62f, 0.64f, 0.68f));
                }
                else // катана
                {
                    _weaponName = "катана";
                    _weaponMul = 1.45f;
                    var blade = new GameObject("Blade");
                    blade.transform.SetParent(weapon.transform, false);
                    blade.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(8, 0.028f, 0.018f, 0.85f, 1);
                    blade.AddComponent<MeshRenderer>().sharedMaterial = MetalMat(new Color(0.62f, 0.64f, 0.68f));
                    var hilt = new GameObject("Hilt");
                    hilt.transform.SetParent(weapon.transform, false);
                    hilt.transform.localPosition = new Vector3(0f, -0.26f, 0f);
                    hilt.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(6, 0.035f, 0.03f, 0.26f, 1);
                    hilt.AddComponent<MeshRenderer>().sharedMaterial = Mat(new Color(0.3f, 0.08f, 0.08f));
                }
            }

            if (i == 1 && _isShieldbearer) // T-010: щит в левой руке (левая = -X)
            {
                var shield = new GameObject("Shield");
                shield.transform.SetParent(elbow, false);
                shield.transform.localPosition = new Vector3(0f, -0.20f, 0.06f);
                shield.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                shield.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
                shield.AddComponent<MeshRenderer>().sharedMaterial = MetalMat(new Color(0.45f, 0.42f, 0.38f));
                shield.transform.localScale = new Vector3(0.34f, 0.05f, 0.44f);
            }
        }

        // Ноги: бедро -> колено -> голень -> голеностоп -> ступня (M42: колени и стопы на пивотах)
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? 0.11f : -0.11f;
            var hip = Empty("HipPivot" + i, root, new Vector3(x, 0.86f, 0f)).transform;
            _hipPivots[i] = hip;

            Limb("Thigh" + i, hip, 0.42f, 0.07f, Pants);
            var knee = Empty("Knee" + i, hip, new Vector3(0f, -0.42f, 0f)).transform;
            _kneePivots[i] = knee;
            Limb("Shin" + i, knee, 0.42f, 0.06f, Pants);
            var ankle = Empty("Ankle" + i, knee, new Vector3(0f, -0.42f, 0f)).transform;
            _footPivots[i] = ankle;
            Part("Foot" + i, ankle, new Vector3(0f, -0.04f, 0.05f), new Vector3(0.10f, 0.07f, 0.22f), PrimitiveType.Cube, Wood);
            Part("Sandal" + i, ankle, new Vector3(0f, -0.078f, 0.05f), new Vector3(0.11f, 0.022f, 0.235f), PrimitiveType.Cube,
                 new Color(0.36f, 0.28f, 0.18f));
        }

        // M42: всё, кроме ног, переезжает под торс — корпус наклоняется, покачивается и скручивается
        var torsoKids = new List<Transform>();
        for (int c = 0; c < root.childCount; c++)
        {
            Transform ch = root.GetChild(c);
            if (ch == _torsoPivot || ch == _hipPivots[0] || ch == _hipPivots[1]) continue;
            torsoKids.Add(ch);
        }
        foreach (var ch in torsoKids) ch.SetParent(_torsoPivot, true);
    }

    /// <summary>B-20: знамя за спиной главаря — древко за левым плечом и полотнище в цветах фракции.</summary>
    private void BuildBanner(Transform root, Color color)
    {
        var pole = new GameObject("BannerPole");
        pole.transform.SetParent(root, false);
        pole.transform.localPosition = new Vector3(-0.10f, 1.05f, -0.20f);
        pole.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
        pole.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(5, 0.02f, 0.02f, 1.7f, 1);
        pole.AddComponent<MeshRenderer>().sharedMaterial = Mat(Wood);

        var cloth = new GameObject("BannerCloth");
        cloth.transform.SetParent(pole.transform, false);
        cloth.transform.localPosition = new Vector3(0f, 1.32f, 0f);
        cloth.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
        cloth.AddComponent<MeshRenderer>().sharedMaterial = Mat(color);
        cloth.transform.localScale = new Vector3(0.52f, 0.40f, 0.03f);
    }

    /// <summary>T-010: знамя сержанта — компактное полотнище в цветах фракции за спиной.</summary>
    private void BuildSergeantBanner(Transform root, Color color)
    {
        var pole = new GameObject("SergeantPole");
        pole.transform.SetParent(root, false);
        pole.transform.localPosition = new Vector3(0.10f, 0.95f, -0.18f);
        pole.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
        pole.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(5, 0.018f, 0.018f, 1.4f, 1);
        pole.AddComponent<MeshRenderer>().sharedMaterial = Mat(Wood);

        var cloth = new GameObject("SergeantCloth");
        cloth.transform.SetParent(pole.transform, false);
        cloth.transform.localPosition = new Vector3(0f, 1.05f, 0f);
        cloth.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
        cloth.AddComponent<MeshRenderer>().sharedMaterial = Mat(color * 0.85f);
        cloth.transform.localScale = new Vector3(0.38f, 0.30f, 0.03f);
    }

    private void Update()
    {
        if (_state == State.Dead)
        {
            AnimateDeath();
            return;
        }

        // T-008: осадные действия героя — таран ворота (E), лестница/вышка (F)
        // Вызывается для каждого бандита, но работает только если герой рядом с соответствующим объектом
        TickSiegeActions();

        // B-12: спутник — отдельная логика (следует за игроком, бьёт врагов)
        // T-005: боец конвоя перехода — та же логика сопровождения
        if (_isCompanion || _heroEscort)
        {
            UpdateCompanion();
            return;
        }

        if (_world == null)
        {
            var wg = FindObjectOfType<WorldGenerator>();
            if (wg != null) _world = wg; else return;
        }
        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
        }

        _attackCooldown -= Time.deltaTime;
        float dt = Time.deltaTime;
        ProcessSwing(); // B-72: фазы замаха — урон в фазе прохода, а не мгновенно

        // T-010: сержант — знамя поднимает дух: раз в 30 с, если рядом 2+ союзных бандитов,
        // +1 репутации своей фракции (до +25, как CheckCampFavor B-67)
        if (_isSergeant) TickSergeantAura();

        // T-011: щитоносец держит строй — не уходит дальше 8 м от ближайшего союзника своей
        // фракции; союзники прикрывают раненого (HP < 30%) — идут к нему в 3 м
        if (!_isCompanion && !_heroEscort) TickFormation();

        float distToPlayer = _player != null ? DistanceFlat(transform.position, _player.position) : 999f;

        // B-66: раненый бандит убегает из боя — HP < 18% (не главарь/босс), герой в 10 м, кулдаун 30 с:
        // 12 с убегает от героя (к точке в 18 м от него), не бьёт; потом возвращается к обычному поведению
        bool fleeing = false;
        if (!_isBoss && !_isChieftain && !BraveImmune && _healthMax > 0f && _health > 0f &&
            _health < 0.18f * _healthMax && distToPlayer <= 10f && Time.time >= _fleeCooldownUntil)
        {
            _fleeUntil = Time.time + 12f;
            _fleeCooldownUntil = _fleeUntil + 30f;
            Debug.Log($"[Bandit] раненый бежит: hp={_health:0}/{_healthMax:0}, ур.{Level}");
        }
        fleeing = Time.time < _fleeUntil;

        // T-013: паника фракции — бандиты дрожат (×0.8 урон через Morale.PanicDamageMul в PowerMul)
        // и бегут от героя (как B-66, но без условия HP: любой боец фракции в панике)
        if (Morale.IsPanicked(_faction) && !_isBoss && !_isChieftain && !BraveImmune && _healthMax > 0f && _health > 0f &&
            distToPlayer <= 12f && Time.time >= _fleeCooldownUntil)
        {
            _fleeUntil = Mathf.Max(_fleeUntil, Time.time + 8f); // паника: 8 с бегства
            _fleeCooldownUntil = _fleeUntil + 15f;               // кулдаун 15 с
        }

        // T-006: капитуляция раненого — HP < 12% (не главарь/босс), герой в 10 м:
        // бандит перестаёт воевать и стоит с поднятыми руками; G в 3 м — связать
        if (!_surrendered && !_isBoss && !_isChieftain && _healthMax > 0f && _health > 0f &&
            _health < 0.12f * _healthMax && distToPlayer <= 10f)
        {
            _surrendered = true;
            SetHostile(false);
            ControlsHint.Notice("Бандит сдаётся! G в 3 м — связать и сдать властям");
            Debug.Log($"[T-006] бандит сдался: hp={_health:0}/{_healthMax:0}, ур.{Level}");
        }

        // T-006: сдавшийся бандит — стоит, не атакует; G в 3 м — связать (уход из Update)
        if (_surrendered)
        {
            if (distToPlayer < 3f && Input.GetKeyDown(KeyCode.G))
            {
                TieUp();
                return; // объект уничтожен
            }
            Animate(0f, dt);
            return;
        }

        // B-75: кровотечение тяжелораненого — HP ≤ 25%, герой в 30 м, раз в 1.0–1.5 с маленькая
        // капля крови (интервал/фаза детерминированы по _bleedId, без UnityEngine.Random).
        // После смерти и при HP > 25% не капает; бюджет ≤ 8 «капающих» (BloodFX.TryBleed).
        if (!IsDead && _healthMax > 0f && _health > 0f && _health <= 0.25f * _healthMax && distToPlayer <= 30f)
        {
            if (_nextBleedT < 0f) _nextBleedT = Time.time + (_bleedId % 10) * 0.1f;
            if (Time.time >= _nextBleedT)
            {
                _nextBleedT = Time.time + (1.0f + 0.1f * (_bleedId % 6)); // интервал 1.0–1.5 с
                if (BloodFX.TryBleed(_bleedId, transform.position, _player != null ? _player.position : transform.position))
                    BloodFX.Burst(transform.position + Vector3.up * 0.8f, new Color(0.5f, 0.08f, 0.06f), 2, 0.6f);
            }
        }
        else
        {
            _nextBleedT = -1f; // сброс: не ранен / мёртв / герой далеко
        }

        // T-016: кровотечение от сильной раны (severity 2 руки/ноги) — потеря HP со временем (2 HP/с, 8 с).
        // Кровотечение останавливается само через 8 с; при смерти сбрасывается.
        if (!IsDead && _health > 0f && (_armSev >= 2 || _legSev >= 2) && Time.time < _bleedWoundUntil)
        {
            if (_nextBleedWoundT < 0f) _nextBleedWoundT = Time.time + 1f;
            if (Time.time >= _nextBleedWoundT)
            {
                _nextBleedWoundT = Time.time + 1f; // тик раз в 1 с
                TakeDamage(2f, Vector3.zero, true); // T-016: потеря HP от кровопотери (смерть обрабатывается в TakeDamage)
            }
        }
        else if (_nextBleedWoundT >= 0f && (IsDead || _health <= 0f || Time.time >= _bleedWoundUntil))
        {
            _nextBleedWoundT = -1f; // кровотечение остановилось
        }

        // B-21: интерес к герою теряется, когда он упал (нокаут/смерть) — цель сбрасывается в
        // AcquireTarget, а после подъёма 12 с фора (как роботы, M19-2)
        if (Knockout.IsDowned || ControlsHint.IsGameOver) _wasDowned = true;
        else if (_wasDowned)
        {
            _wasDowned = false;
            _graceUntil = Time.time + 12f;
            Debug.Log("[AI] интерес к герою потерян (бандиты)");
        }

        // B-12: найм спутника по клавише G (рядом с нейтральным NPC, есть золото, меньше 2 спутников)
        // B-30: бывший пленник — найм бесплатный, уровень = тир лагеря + 1
        // B-48: G у спутника — переключить «ждать здесь» / «следовать»
        if (!Hostile && distToPlayer < 3f && Input.GetKeyDown(KeyCode.G))
        {
            if (_isCompanion)
            {
                // B-48: приказ спутнику
                ToggleWaitOrder();
            }
            else if (Companion.AliveCount < 2)
            {
                if (_exPrisoner)
                {
                    // Бесплатный найм бывшего пленника
                    SetCompanion(true);
                    ControlsHint.Notice("Освобождённый пленник вступает в отряд!");
                    GameAudio.PlayAt(transform.position, GameAudio.Hit, 0.5f, 1.0f);
                    Debug.Log($"[Prisoner] освобождённый пленник нанят бесплатно, уровень={Level}");
                }
                else
                {
                    // T-015: именной наёмник — своя цена (учитывает черту и уровень); обычный наёмник — 50 золота
                    int cost = _namedPrice > 0 ? _namedPrice : 50;
                    if (Inventory.Get("золото") >= cost)
                    {
                        Inventory.Remove("золото", cost);
                        SetCompanion(true);
                        string who = !string.IsNullOrEmpty(_namedTitle) ? $"{_namedTitle} ({TraitRus(_namedTrait)})" : "Наёмник";
                        ControlsHint.Notice($"{who} нанят! (-{cost} золота)");
                        GameAudio.PlayAt(transform.position, GameAudio.Hit, 0.5f, 1.0f);
                        Debug.Log($"[Recruit] {who} нанят, уровень={Level}, -{cost} золота");
                    }
                    else
                    {
                        ControlsHint.Notice($"Нужно {cost} золота для найма");
                    }
                }
            }
        }

        // Фракционная вражда: сначала ищем чужака-фракционера, потом игрока.
        // Цель пересматривается раз в 0.6 с — дешевле, чем перебор каждый кадр.
        _retargetTimer -= dt;
        if (_retargetTimer <= 0f)
        {
            _retargetTimer = 0.6f;
            AcquireTarget(distToPlayer);
        }

        Vector3 moveDir = Vector3.zero;
        float speed = 0f;

        // B-66: раненый убегает — бежит от героя (к точке в 18 м от него), не бьёт и не стреляет
        if (fleeing && _player != null)
        {
            Vector3 away = transform.position - _player.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f) away = new Vector3(1f, 0f, 0f);
            Vector3 toFlee = _player.position + away.normalized * 18f - transform.position;
            toFlee.y = 0f;
            if (toFlee.magnitude > 0.7f)
            {
                moveDir = toFlee.normalized;
                speed = Mathf.Min(4.2f, 2.8f + 0.14f * Level);
            }
        }
        else if (_state == State.Wander)
        {
            if (_forcedTarget.HasValue || _raid != null)
                _wanderTimer = 2f; // караван/налёт: цель не перекручивать
            else
            {
                _wanderTimer -= dt;
                if (_wanderTimer <= 0f)
                {
                    _wanderTimer = Random.Range(2f, 5f);
                    if (_patrolMaxR > 0f)
                    {
                        // N-2: патруль идёт по кольцу вокруг лагеря (угол медленно «загибается»)
                        _patrolAngle += Random.Range(0.6f, 1.6f) * (Random.value < 0.5f ? -1f : 1f);
                        float r = _patrolMinR + (_patrolMaxR - _patrolMinR) *
                                  (0.5f + 0.5f * Mathf.Sin(_patrolAngle * 0.37f + _spawnPos.x));
                        _wanderTarget = _patrolCenter + new Vector3(Mathf.Cos(_patrolAngle) * r, 0f, Mathf.Sin(_patrolAngle) * r);
                    }
                    else
                    {
                        _wanderTarget = transform.position + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f));
                        if (_homeRadius > 0f)
                        {
                            Vector3 fromHome = _wanderTarget - _home;
                            fromHome.y = 0f;
                            if (fromHome.magnitude > _homeRadius)
                                _wanderTarget = _home + fromHome.normalized * _homeRadius;
                        }
                    }
                }
            }
            Vector3 dest = _wanderTarget;
            if (_raid != null)
            {
                // B-16: отряд идёт кучно — отставшие (дальше 6 м от точки сбора) подтягиваются
                // к ней ускоренным ходом, остальные идут к цели налёта
                bool straggler = DistanceFlat(transform.position, _raid.Anchor) > RaidSpread;
                dest = straggler ? _raid.Anchor : _raid.Goal;
                Vector3 toAnchor = _raid.Anchor - transform.position;
                toAnchor.y = 0f;
                Vector3 toGoal = _raid.Goal - transform.position;
                toGoal.y = 0f;
                speed = RaidSpeed * (straggler && Vector3.Dot(toAnchor, toGoal) > 0f ? 1.45f : 1f);
            }
            else if (_forcedTarget.HasValue)
            {
                dest = _forcedTarget.Value;
                speed = 1.8f;
            }
            else speed = 1.4f;

            Vector3 to = dest - transform.position;
            to.y = 0f;
            if (to.magnitude > 0.7f)
                moveDir = to.normalized;
            else
                speed = 0f;
        }
        else // Chase: цель — чужак-фракционер или игрок
        {
            Transform target = _targetBandit != null ? _targetBandit.transform : _player;
            if (target != null)
            {
                Vector3 toT = target.position - transform.position;
                toT.y = 0f;
                float dist = toT.magnitude;
                float reach = _targetBandit != null ? 1.5f : 1.6f;
                // B-60: копейщик бьёт дальше — 2.8 м (вблизи < 1.5 м как обычный)
                if (_isSpearman && _targetBandit == null && dist > 1.5f) reach = SpearReach;

                // B-8: лучник держит дистанцию 7-16 м, стреляет раз в 2.2-3 с
                bool isArcherChasingPlayer = _isArcher && _targetBandit == null && _player != null;
                if (isArcherChasingPlayer)
                {
                    // Лучник: если игрок ближе 6 м — ближний бой, иначе держим дистанцию
                    if (dist < 6f)
                    {
                        // В ближнем бою: как обычный бандит
                        if (dist > reach && _attackCooldown <= 0f)
                        {
                            _attackCooldown = _isSpearman ? 1.2f * 1.35f : 1.2f; // B-60: копейщик — задержка ×1.35
                            StartSwing(null); // B-72: замах — урон придёт в фазе прохода
                        }
                    }
                    else if (dist > 16f)
                    {
                        // Слишком далеко — приближаемся
                        moveDir = toT.normalized;
                        speed = Mathf.Min(4.2f, 2.8f + 0.14f * Level);
                    }
                    else if (dist < 7f)
                    {
                        // Слишком близко — отступаем
                        moveDir = -toT.normalized;
                        speed = 2.0f;
                    }
                    else
                    {
                        // В рабочей дистанции (7-16 м): стоя, стреляем раз в 2.2-3 с
                        _shootCooldown -= dt;
                        if (_shootCooldown <= 0f)
                        {
                            // B-53: в бурю кулдаун ×1.5
                            float baseCooldown = Random.Range(2.2f, 3f);
                            _shootCooldown = baseCooldown * (DayNightCycle.StormMul < 1f ? 1.5f : 1f);
                            ShootArrow();
                        }
                    }
                }
                else
                {
                    // Обычная логика: чужак-фракционер или игрок в ближнем бою
                    Vector3 dir = toT.normalized;
                    // B-76: обход с фланга — если игрока гонят 2+ бандита (в 12 м), идти не
                    // прямо на героя, а к точке подхода сбоку: перпендикуляр вправо/влево на
                    // 1.4–1.8 м; сторона детерминированно по порядку среди преследователей
                    // (_bleedId: чётные — влево, нечётные — вправо). Вблизи (dist <= reach + 0.2)
                    // и в одиночном преследовании — обычная атака, как раньше.
                    if (_targetBandit == null && _player != null && _stagger <= 0f && dist > reach + 0.2f)
                    {
                        int rank = FlankRank();
                        if (rank >= 0 && toT.sqrMagnitude > 0.0001f)
                        {
                            Vector3 toH = toT.normalized;
                            Vector3 perp = Vector3.Cross(Vector3.up, toH);
                            float offset = 1.4f + 0.1f * (_bleedId % 5); // 1.4–1.8 м
                            int side = (rank % 2 == 0) ? 1 : -1;
                            Vector3 approach = _player.position + perp * side * offset;
                            Vector3 fdir = approach - transform.position;
                            fdir.y = 0f;
                            if (fdir.sqrMagnitude > 0.0001f) dir = fdir.normalized;
                        }
                    }
                    if (dist > reach)
                    {
                        moveDir = dir;
                        speed = Mathf.Min(4.2f, 2.8f + 0.14f * Level);
                    }
                    else if (_attackCooldown <= 0f)
                    {
                        _attackCooldown = _isSpearman ? 1.2f * 1.35f : 1.2f; // B-60: копейщик — задержка ×1.35
                        StartSwing(_targetBandit); // B-72: замах — урон придёт в фазе прохода
                    }
                }
            }
        }

        // N-2: патруль не преследует игрока дальше, чем на maxR+25 от лагеря — возвращается домой
        if (_patrolMaxR > 0f && _state == State.Chase)
        {
            Vector3 fromC = transform.position - _patrolCenter;
            fromC.y = 0f;
            if (fromC.magnitude > _patrolMaxR + 25f)
            {
                _state = State.Wander;
                _patrolAngle = Mathf.Atan2(fromC.z, fromC.x);
                _wanderTimer = 0.1f;
            }
        }

        // Расталкивание, чтобы стая не сваливалась в кучу
        Vector3 sep = Vector3.zero;
        foreach (var other in _all)
        {
            if (other == this || other._state == State.Dead) continue;
            Vector3 d = transform.position - other.transform.position;
            d.y = 0f;
            float m = d.magnitude;
            if (m < 0.9f && m > 0.001f) sep += d / m * (0.9f - m);
        }

        // оглушение: бандит замирает на четверть секунды
        if (_stagger > 0f)
        {
            _stagger -= dt;
            moveDir = Vector3.zero;
            speed = 0f;
        }

        // во время погони бандит смотрит на свою цель (чужак или игрок)
        float targetYaw = _yaw;
        Transform chaseTarget = _targetBandit != null ? _targetBandit.transform : _player;
        if (!fleeing && _state == State.Chase && chaseTarget != null)
        {
            Vector3 toT = chaseTarget.position - transform.position;
            targetYaw = Mathf.Atan2(toT.x, toT.z) * Mathf.Rad2Deg;
        }
        else if (moveDir.sqrMagnitude > 0.0001f)
            targetYaw = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg;

        Vector3 move = moveDir * speed + sep * 2.2f;
        move *= WoundMoveMul; // T-016: рана ноги снижает скорость
        if (move.sqrMagnitude > 0.0001f)
        {
            move = Vector3.ClampMagnitude(move, 4.5f);
            transform.position += move * dt;
        }
        _yaw = Mathf.LerpAngle(_yaw, targetYaw, 1f - Mathf.Exp(-8f * dt));

        float cx = transform.position.x;
        float cz = transform.position.z;
        transform.position = new Vector3(cx, _world.GetHeight(cx, cz), cz);
        transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

        Animate(speed, dt);
    }

    /// <summary>
    /// Выбор цели: ближайший враждебный фракционер в 18 м, иначе игрок в 14 м.
    /// Нейтралы не воюют вообще, а драка с чужаком важнее игрока — как в Kenshi,
    /// где банды дерутся между собой без участия игрока.
    /// </summary>
    private void AcquireTarget(float distToPlayer)
    {
        _targetBandit = null;
        // B-21: лежащего/мёртвого героя не преследуют — цель сбрасывается к патрулю/лагерю
        if (!Hostile || Knockout.IsDowned || ControlsHint.IsGameOver)
        {
            if (_state == State.Chase) _state = State.Wander;
            return;
        }

        Bandit best = null;
        float bestDist = 18f;
        foreach (var other in _all)
        {
            if (other == this || other.IsDead || !other.Hostile) continue;
            if (!FactionRelations.AreHostile(_faction, other._faction)) continue;
            float d = DistanceFlat(transform.position, other.transform.position);
            // T-010: приоритет целей — сержант целит во вражеских лучников (бонус «престижа»:
            // лучник считается «ближе» на 6 м), двуручник — в слабых (уровень ниже на 2+:
            // «ближе» на 4 м). Остальные — как раньше (ближайший).
            float effective = d;
            if (_isSergeant && other.IsArcher) effective -= 6f;
            if (_isTwoHander && other.Level <= Level - 2) effective -= 4f;
            if (effective < bestDist) { bestDist = effective; best = other; }
        }

        if (best != null)
        {
            _targetBandit = best;
            _state = State.Chase;
            return;
        }

        // M24 (Agent A): из скрытности героя замечают позже — спереди ~6 м, со спины ~3,6 м
        // B-50: пыльная буря снижает обнаружение (×0.6)
        // T-017: ночью бандиты видят дальше (×1.5), в джунглях/болоте — хуже обзор (×0.7)
        float detect = Stealth.DetectRange(14f * DayNightCycle.StormMul, transform);
        if (DayNightCycle.IsNight) detect *= 1.5f;
        Biome biome = BiomeMap.At(transform.position.x, transform.position.z);
        if (biome == Biome.Jungle || biome == Biome.Swamp) detect *= 0.7f;
        bool inGrace = Time.time < _graceUntil;
        if (!inGrace && distToPlayer < detect) _state = State.Chase;
        else if (_state == State.Chase && (inGrace || distToPlayer > detect + 6f)) _state = State.Wander;
    }

    /// <summary>
    /// B-76: порядок этого бандита среди других преследователей игрока в 12 м — сколько из
    /// них имеют меньший _bleedId (детерминированная сторона фланга: чётные ранги — влево,
    /// нечётные — вправо). -1 — других преследователя рядом нет (одиночная погоня, фланг не нужен).
    /// </summary>
    private int FlankRank()
    {
        if (!IsChasingPlayer) return -1;
        int others = 0, smaller = 0;
        foreach (var other in _all)
        {
            if (other == this || other.IsDead || !other.Hostile || !other.IsChasingPlayer) continue;
            if (DistanceFlat(transform.position, other.transform.position) > 12f) continue;
            others++;
            if (other._bleedId < _bleedId) smaller++;
        }
        return others == 0 ? -1 : smaller;
    }

    // ==================== B-72: фазы замаха (замах → проход → возврат) ====================

    /// <summary>
    /// B-72: начать замах — только анимация и звук, урон НЕ наносится (придёт в фазе прохода).
    /// targetBandit — цель (null — игрок). У копейщика/главаря длительность и момент прохода больше.
    /// </summary>
    private void StartSwing(Bandit targetBandit)
    {
        _swingT = 0f;
        _swingPending = true;
        _swingTargetBandit = targetBandit;
        bool heavy = _isSpearman || _isChieftain;
        // T-010: двуручник — замах медленнее (0.65 с), щитоносец — обычный
        _swingDur = _isTwoHander ? 0.65f : (heavy ? 0.55f : 0.45f);
        _swingHitAt = _isTwoHander ? 0.30f : (heavy ? 0.24f : 0.18f);
        // тихий свист замаха (B-70 звук уже был — теперь только на замахе, проход даст отдельный звук)
        GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.Swing,
            _isChieftain ? 0.30f : (_isSpearman ? 0.24f : 0.26f),
            _isSpearman ? 0.85f : Random.Range(0.9f, 1.05f));
    }

    /// <summary>
    /// B-72: обработать фазы замаха — в момент прохода (_swingT >= _swingHitAt) нанести урон один раз,
    /// если цель ещё в радиусе; сбросить замах без урона если бандит оглушён, убегает (B-66), мёртв или цель ушла.
    /// Вызывается каждый кадр из Update (до движения/анимации).
    /// </summary>
    private void ProcessSwing()
    {
        if (_swingT < 0f) return; // замах не идёт
        _swingT += Time.deltaTime;

        if (_swingPending)
        {
            // сброс без урона: оглушение, побег (B-66), смерть
            bool cancel = _stagger > 0f || IsFleeing || _state == State.Dead || _health <= 0f;
            // цель ушла/умерла — тоже сброс
            if (!cancel)
            {
                if (_swingTargetBandit != null)
                {
                    if (_swingTargetBandit.IsDead) cancel = true;
                    else if (DistanceFlat(transform.position, _swingTargetBandit.transform.position) > 1.8f) cancel = true;
                }
                else
                {
                    // радиус отмены: reach + 0.3 (обычный 1.6+0.3=1.9; копейщик бьёт с 2.8 м)
                    float cancelDist = _isSpearman ? SpearReach + 0.3f : 1.9f;
                    if (_player == null) cancel = true;
                    else if (DistanceFlat(transform.position, _player.position) > cancelDist) cancel = true;
                }
            }

            if (cancel)
            {
                _swingPending = false;
                _swingTargetBandit = null;
                _swingT = -1f; // замах сброшен без урона
                return;
            }

            // фаза прохода: урон один раз
            if (_swingT >= _swingHitAt)
            {
                _swingPending = false;
                Bandit victim = _swingTargetBandit;
                _swingTargetBandit = null;
                if (victim != null)
                {
                    // междоусобица: урон фракционеру (цель замаха, запомнена в StartSwing)
                    victim.TakeDamage((6f + 2f * Level) * PowerMul, transform.position);
                    if (victim == _targetBandit && victim.IsDead) _targetBandit = null;
                }
                else
                {
                    HitPlayer();
                }
                // звук прохода: Swing (0.35-0.45), для главаря SwingHeavy
                if (_isChieftain)
                    GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.SwingHeavy, 0.45f, 0.9f);
                else
                    GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.Swing, 0.40f, Random.Range(0.95f, 1.05f));
            }
        }

        // замах завершён — сброс (анимация в Animate дорисует возврат)
        if (_swingT >= _swingDur) _swingT = -1f;
    }

    private void HitPlayer()
    {
        if (_playerCombat == null && _player != null)
            _playerCombat = _player.GetComponent<SwordCombat>();
        if (_playerCombat != null)
        {
            // T-102: обезоруженный бандит бьёт кулаками — урон ×0.5
            float mul = IsDisarmed ? 0.5f : 1f;
            _playerCombat.TakeDamage((6f + 2f * Level) * PowerMul * mul, gameObject);
        }
    }

    /// <summary>B-8: выстрел стрелой из лука (лучник держит дистанцию 7-16 м).</summary>
    private void ShootArrow()
    {
        if (_player == null) return;

        // Простая проверка видимости: стрела не летит сквозь рельеф
        // (проверяем высоту земли вдоль траектории — если она выше, не стреляем)
        var wg = FindObjectOfType<WorldGenerator>();
        if (wg != null)
        {
            Vector3 toPlayer = _player.position - transform.position;
            float dist = toPlayer.magnitude;
            if (dist < 1f) return; // слишком близко

            // Проверка: линия от лучника к игроку не пересекает холм
            // (упрощённо: сравниваем высоту игрока и земли посередине)
            Vector3 mid = (transform.position + _player.position) * 0.5f;
            float groundMid = wg.GetHeight(mid.x, mid.z);
            float archerY = transform.position.y;
            float playerY = _player.position.y;
            float lineY = Mathf.Lerp(archerY, playerY, 0.5f);
            if (groundMid > lineY + 0.5f) return; // холм мешает — не стреляем
        }

        // Стрела летит в игрока
        Vector3 dir = (_player.position - transform.position).normalized;

        // B-53: в бурю разброс ±8–12° и кулдаун ×1.5
        if (DayNightCycle.StormMul < 1f)
        {
            float spread = Random.Range(8f, 12f) * Mathf.Deg2Rad;
            float yaw = Random.Range(-spread, spread);
            dir = Quaternion.Euler(0f, yaw, 0f) * dir;
            Debug.Log("[Storm] выстрел в бурю: разброс");
        }

        GameAudio.PlayAt(transform.position + Vector3.up * 1.5f, GameAudio.BowShot, 0.5f, Random.Range(0.95f, 1.05f)); // B-70: звук выстрела
        Arrow.Fire(transform.position + Vector3.up * 1.5f, dir, gameObject);
    }

    public float Health => Mathf.Max(0f, _health);

    /// <summary>Множитель силы удара: оружие × деморализация (B-20: новичок сломленного лагеря бьёт на 20% слабее);
    /// T-010: двуручник ×1.4 (тяжёлый замах), щитоносец ×0.8 (бьёт щитом);
    /// T-013: паника фракции ×0.8 (дрожат); T-015: снайпер ×1.3 (меткий выстрел).</summary>
    private float PowerMul => _weaponMul * (_demoralized ? DemoralizedMul : 1f) * RoleDamageMul * TraitDamageMul * WoundDmgMul * Morale.PanicDamageMul(_faction) * _zoneDamageMul;

    /// <summary>T-015: множитель урона черты: снайпер ×1.3 (меткий выстрел с дистанции), прочие 1.</summary>
    private float TraitDamageMul => _namedTrait == NamedTrait.Sniper ? 1.3f : (_namedTrait == NamedTrait.Cruel ? 1.15f : 1f); // T-015/T-062: снайпер ×1.3, жестокий ×1.15

    /// <summary>T-010: множитель урона роли: двуручник 1.4, щитоносец 0.8, прочие 1.</summary>
    private float RoleDamageMul => _isTwoHander ? 1.4f : (_isShieldbearer ? 0.8f : 1f);

    /// <summary>Оглушение от парирования: атакующий теряет равновесие.</summary>
    public void Stagger(float seconds) => _stagger = Mathf.Max(_stagger, seconds);

    /// <summary>
    /// Урон бандиту: отбрасывание, оглушение, брызги. killedByPlayer отделяет честное
    /// убийство (уровень игрока, добыча) от смерти в междоусобной драке фракций.
    /// </summary>
    public void TakeDamage(float amount, Vector3 fromPos = default, bool killedByPlayer = false)
    {
        if (_state == State.Dead) return;

        // T-011: щитоносец блокирует удары спереди — 35% шанс, урон ×0.5
        // (атака «спереди»: атакующий в конусе взгляда ±60°)
        if (_isShieldbearer && fromPos != Vector3.zero && amount > 0f)
        {
            Vector3 toAttacker = fromPos - transform.position;
            toAttacker.y = 0f;
            if (toAttacker.sqrMagnitude > 0.0001f)
            {
                Vector3 fwd = transform.forward;
                fwd.y = 0f;
                float dot = Vector3.Dot(toAttacker.normalized, fwd);
                if (dot > 0.5f && Random.value < 0.35f)
                {
                    amount *= 0.5f;
                    _blocksCount++; // T-011: счётчик блоков (для теста)
                    GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.Hit, 0.25f, 1.3f);
                    Debug.Log($"[T-011] щитоносец заблокировал удар: урон {amount:0} (было ×2)");
                }
            }
        }

        _health -= amount;
        _lastDamageTime = Time.time; // B-78: отсчёт 5 с до регена спутника

        // T-016: ранения частей тела — попадание с шансом clamp(amount/60, 0.1, 0.5) ранит руку или ногу (50/50),
        // severity +1 (макс 2). Сильная рана (severity 2) вызывает кровотечение (потеря HP со временем).
        if (amount > 0f && _health > 0f)
        {
            float woundChance = Mathf.Clamp(amount / 60f, 0.1f, 0.5f);
            if (Random.value < woundChance)
            {
                bool hitArm = Random.value < 0.5f;
                if (hitArm)
                {
                    if (_armSev < 2) _armSev++;
                }
                else
                {
                    if (_legSev < 2) _legSev++;
                }
                // сильная рана (severity 2) → кровотечение: потеря HP со временем (8 с)
                if (_armSev >= 2 || _legSev >= 2)
                {
                    _bleedWoundUntil = Time.time + 8f; // кровотечение длится 8 с (обновляется при новой сильной ране)
                    if (_nextBleedWoundT < 0f) _nextBleedWoundT = Time.time + 1f;
                }
            }
        }

        // B-70: звук получения урона (FleshHit), кулдаун 0.15 с чтобы не спамить
        if (Time.time - _lastFleshHitSound >= 0.15f)
        {
            _lastFleshHitSound = Time.time;
            GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.FleshHit, 0.30f, Random.Range(0.95f, 1.05f));
        }

        // отброс от атакующего + короткое оглушение
        if (fromPos != Vector3.zero)
        {
            Vector3 kb = transform.position - fromPos;
            kb.y = 0f;
            if (kb.sqrMagnitude > 0.0001f)
                transform.position += kb.normalized * 0.3f;
        }
        _stagger = 0.25f;
        // B-6: направленный всплеск от точки удара
        Vector3 bdir = fromPos != Vector3.zero ? (transform.position - fromPos).normalized + Vector3.up * 0.4f : Vector3.up;
        BloodFX.BurstDirectional(transform.position + Vector3.up * 1.2f, bdir, new Color(0.5f, 0.08f, 0.06f), 8);

        if (_health <= 0f)
        {
            GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.Death, 0.65f, Random.Range(0.9f, 1.05f)); // B-70: звук смерти
            _state = State.Dead;
            IsDead = true;
            KillRegistry.Record("bandit", _spawnPos, Level);
            CheckCampFavor(); // B-67: репутация с фракцией лагеря за голову её врага (герой в 35 м от лагеря)
            if (killedByPlayer) CampAlarm(transform.position); // B-73: тревога лагеря — оповестить соседей той же фракции

            // B-20: смерть главаря 3-го тира ломает лагерь
            if (_isChieftain)
            {
                Debug.Log($"[Camp] главарь лагеря ({_home.x:0},{_home.z:0}) пал");
                BanditCamp.OnChieftainDead(this);
                GameProgress.ChieftainsKilled++; // B-33: счётчик для квестов chief

                // B-51: знамя лагеря как трофей (1 шт. на главаря)
                if (killedByPlayer)
                {
                    Inventory.Add("знамя лагеря", 1, false);
                    ControlsHint.Notice("[Chieftain] знамя лагеря добыто");
                    Debug.Log("[Chieftain] знамя лагеря добыто");
                }
            }

            // B-17: у враждебного бандита остаётся труп с лутом (спутники и нейтралы лута не несут);
            // B-20: в трупе главаря — 100–200 золота и редкое оружие/броня;
            // B-86: уровень бандита передаётся в CorpseLoot (золото/шанс предмета зависят от уровня)
            if (Hostile && !_isCompanion)
                _corpse = _isChieftain
                    ? CorpseLoot.Attach(gameObject, CorpseLoot.Kind.Chieftain, _chiefWeaponId, _chiefArmorId, 10)
                    : CorpseLoot.Attach(gameObject, CorpseLoot.Kind.Bandit, level: Level);

            if (_torch != null) _torch.SetLit(false); // B-19: выпавший из руки факел гаснет

            // T-013: мораль фракции падает при гибели бойца (главарь — сильнее)
            if (Hostile && !_isCompanion)
                Morale.OnBanditDeath(_faction, _isChieftain);

            if (killedByPlayer)
            {
                // B-88: убийство нейтрала — преступление (−2 в Reputation.OnBanditKilled);
                // спутники и бывшие пленные не штрафуются
                bool exemptNeutralCrime = _faction == Faction.Neutral && (_isCompanion || _exPrisoner);
                if (!exemptNeutralCrime)
                    Reputation.OnBanditKilled(_faction, !Hostile);
                if (Hostile)
                {
                    GameProgress.OnBanditKilled(Level, _isChieftain || _isBoss); // M30: опыт по уровню (главарь/босс ×1.5)
                    QuestSystem.Instance.NotifyEnemyKilled(Level, Factions.Id(_faction)); // N-3: зачистка по фракции
                    if (_isBoss && !_isChieftain) // N-1; B-20: лут главаря 3-го тира лежит в трупе (CorpseLoot)
                    {
                        // N-1: главарь дропает редкое снаряжение и золото
                        Equipment.UnlockWeapon(_bossWeaponId);
                        int bossGold = 120 + Level * 20;
                        Inventory.Add("золото", bossGold);
                        ControlsHint.Notice($"Главарь повержен: {Equipment.WeaponName(_bossWeaponId)} в рюкзаке, +{bossGold} золота");
                    }
                }
                else
                {
                    ControlsHint.Notice("Вы убили нейтрала. Пустошь это помнит...");
                    CityWatch.ReportCrime(transform.position); // стража города берётся за оружие
                }
                Inventory.Add(_weaponName ?? "дубина");
                Inventory.Add("золото", Random.Range(1, 5));
            }
            else
            {
                Debug.Log($"[Fight] {Factions.Russian(_faction)} пал в междоусобной драке (уровень {Level})");
            }

            GameAudio.PlayAt(transform.position, GameAudio.Thud, 0.9f, 1f);
            _deathT = 0f;
            BloodFX.Burst(transform.position + Vector3.up * 1.0f, new Color(0.45f, 0.07f, 0.05f), 16, 3f);
            BloodFX.Pool(transform.position, 0.95f); // M38: лужа крови на земле

            // B-14: если это караванщик — выбросить груз и дать репутацию
            if (!Hostile && _faction == Faction.Neutral)
                Caravan.OnMemberKilled(this, killedByPlayer);

            // T-003: если это противник турнира — дать награду
            if (TournamentTag && killedByPlayer)
                Tournament.OnTournamentVictory(transform.position);
        }
    }

    private void Animate(float speed, float dt)
    {
        _animTime += dt;
        float gait = Mathf.Clamp01(speed / 4.2f);
        _legPhase += speed * dt * (2.6f + 0.5f * gait);
        float s = Mathf.Sin(_legPhase);
        float c = Mathf.Cos(_legPhase);
        float idle = 1f - gait;

        // M42: ноги — бедро, колено на маховой фазе, перекат стопы
        float amp = gait > 0.01f ? Mathf.Lerp(10f, 34f, gait) : 0f;
        float hipTwist = s * 4.5f * gait;
        if (_hipPivots[0] != null) _hipPivots[0].localRotation = Quaternion.Euler(s * amp, hipTwist, 0f);
        if (_hipPivots[1] != null) _hipPivots[1].localRotation = Quaternion.Euler(-s * amp, -hipTwist, 0f);
        float kneeAmp = Mathf.Lerp(20f, 55f, gait);
        float bendL = Mathf.Max(0f, -c) * kneeAmp + 5f * gait + 2f;
        float bendR = Mathf.Max(0f, c) * kneeAmp + 5f * gait + 2f;
        if (_kneePivots[0] != null) _kneePivots[0].localRotation = Quaternion.Euler(bendL, 0f, 0f);
        if (_kneePivots[1] != null) _kneePivots[1].localRotation = Quaternion.Euler(bendR, 0f, 0f);
        if (_footPivots[0] != null)
        {
            _footPivots[0].localRotation = Quaternion.Euler(Mathf.Clamp(c * 14f * gait, -13f, 11f), 0f, 0f);
            _footPivots[1].localRotation = Quaternion.Euler(Mathf.Clamp(-c * 14f * gait, -13f, 11f), 0f, 0f);
        }

        // M42: руки — мах в противофазе ног, локти сгибаются; в покое — дыхание
        float armAmp = amp * 0.85f;
        float idleBreath = Mathf.Sin(_animTime * 1.5f + _idleSeed) * idle;
        if (_armPivots[0] != null) _armPivots[0].localRotation = Quaternion.Euler(-s * armAmp + idleBreath * 1.5f, 0f, -4f);
        if (_armPivots[1] != null) _armPivots[1].localRotation = Quaternion.Euler(s * armAmp - idleBreath * 1.5f, 0f, 4f);
        float elbowAmp = Mathf.Lerp(10f, 34f, gait);
        if (_elbowPivots[0] != null) _elbowPivots[0].localRotation = Quaternion.Euler(-elbowAmp - Mathf.Max(0f, -s) * 8f * gait, 0f, 0f);
        if (_elbowPivots[1] != null) _elbowPivots[1].localRotation = Quaternion.Euler(-elbowAmp - Mathf.Max(0f, s) * 8f * gait, 0f, 0f);

        // M42: корпус — наклон вперёд на бегу, покачивание, скрутка; голова стабилизируется
        float torsoTwist = -s * 5.5f * gait;
        float stagger = Mathf.Clamp01(_stagger / 0.25f);
        if (_torsoPivot != null)
        {
            _torsoPivot.localRotation = Quaternion.Euler(
                4f * gait + Mathf.Abs(s) * 1.5f * gait + idleBreath * 1.2f - stagger * 14f,
                torsoTwist, s * 1.8f * gait - stagger * 10f);
            Vector3 tp = _torsoPivot.localPosition;
            tp.y = 0.90f + Mathf.Abs(s) * Mathf.Lerp(0.01f, 0.035f, gait) - 0.015f * gait - stagger * 0.03f;
            tp.z = 0f;
            _torsoPivot.localPosition = tp;
        }
        if (_headPivot != null)
            _headPivot.localRotation = Quaternion.Euler(-3f * gait - idleBreath * 0.8f + stagger * 8f,
                                                        -torsoTwist * 0.7f + Mathf.Sin(_animTime * 0.4f + _idleSeed) * 6f * idle, 0f);

        // T-006: сдавшийся поднимает руки — видно без подсказки
        if (_surrendered)
        {
            if (_armPivots[0] != null) _armPivots[0].localRotation = Quaternion.Euler(-150f, 0f, -12f);
            if (_armPivots[1] != null) _armPivots[1].localRotation = Quaternion.Euler(-150f, 0f, 12f);
            if (_elbowPivots[0] != null) _elbowPivots[0].localRotation = Quaternion.Euler(-20f, 0f, 0f);
            if (_elbowPivots[1] != null) _elbowPivots[1].localRotation = Quaternion.Euler(-20f, 0f, 0f);
        }

        if (_swingT >= 0f)
        {
            // B-72: фазы замаха — замах (назад-вверх) → проход (вперёд-вниз) → возврат.
            // _swingT инкрементируется в ProcessSwing (осн. путь) или в UpdateCompanion (спутник);
            // здесь только анимация. M42: корпус и левая рука добавляют вес удару.
            float t = Mathf.Clamp01(_swingT / _swingDur);
            float hitT = _swingHitAt / _swingDur; // момент прохода в нормализованных долях
            float armX, roll, torsoX, torsoY, lunge;
            if (t < hitT)
            {
                // замах: рука отводится назад-вверх (+35°..+50°, крен -15°), корпус назад и в замах
                float w = t / hitT; // 0..1 внутри замаха
                armX = Mathf.Lerp(35f, 50f, w);
                roll = -15f;
                torsoX = -6f * w;
                torsoY = 12f * w;
                lunge = 0f;
            }
            else
            {
                // проход: резко вперёд-вниз (-120°..0°), затем возврат к стойке; корпус подаётся вперёд
                float w = (t - hitT) / (1f - hitT); // 0..1 внутри прохода+возврата
                armX = Mathf.Lerp(-120f, 0f, w) + Mathf.Lerp(10f, 0f, w);
                roll = 0f;
                torsoX = Mathf.Lerp(14f, 0f, w);
                torsoY = Mathf.Lerp(-10f, 0f, w);
                lunge = Mathf.Sin(Mathf.Clamp01(w) * Mathf.PI) * 0.06f;
            }
            if (_armPivots[0] != null)
                _armPivots[0].localRotation = Quaternion.Euler(armX, 0f, roll);
            if (_armPivots[1] != null)
                _armPivots[1].localRotation = Quaternion.Euler(-torsoY * 0.8f, 0f, 10f + torsoX * 0.4f);
            if (_elbowPivots[0] != null && t >= hitT)
                _elbowPivots[0].localRotation = Quaternion.Euler(-12f, 0f, 0f);
            if (_torsoPivot != null)
            {
                Vector3 tp = _torsoPivot.localPosition;
                tp.z = lunge;
                _torsoPivot.localPosition = tp;
                _torsoPivot.localRotation = Quaternion.Euler(torsoX, torsoY, 0f);
            }
            if (_headPivot != null) _headPivot.localRotation = Quaternion.Euler(-torsoX * 0.4f, -torsoY * 0.5f, 0f);
        }
    }

    /// <summary>Тихое удаление без лута/уровня (KillRegistry после загрузки сохранения, D-04).</summary>
    public void SilentRemove()
    {
        if (_state == State.Dead) return;
        _state = State.Dead;
        IsDead = true;
        if (_isChieftain) BanditCamp.OnChieftainDead(this); // B-20: после загрузки сейва лагерь остаётся без главаря
        Destroy(gameObject);
    }

    // B-67: время последнего уведомления о благе лагеря (кулдаун 20 с); -999 — первое уведомление проходит всегда
    private static float _lastCampFavorNotice = -999f;

    /// <summary>
    /// B-67: репутация с фракцией лагеря за голову её врага — когда бандит фракции X погибает,
    /// а герой в 35 м от лагеря фракции Y, враждебной X (FactionRelations.AreHostile):
    /// Reputation.Add(Y, +1) (не выше +25), уведомление «Фракция Y: +1 репутации за голову врага»
    /// (не чаще раза в 20 с), лог [Rep]. За нейтралов/своих не даётся (AreHostile их исключает).
    /// </summary>
    private void CheckCampFavor()
    {
        var camps = BanditCamp.Camps;
        if (camps == null || camps.Count == 0) return;
        foreach (var camp in camps)
        {
            Faction y = camp.faction;
            if (y == _faction) continue;                           // не за своих
            if (!FactionRelations.AreHostile(_faction, y)) continue; // только враждебные (Нейтралы — никогда)
            if (DistanceFlat(transform.position, camp.center) > 35f) continue;  // труп у лагеря (35 м)
            if (Reputation.Get(y) >= 25) continue;                   // не выше +25
            Reputation.Add(y, 1);
            if (Time.time - _lastCampFavorNotice >= 20f)
            {
                _lastCampFavorNotice = Time.time;
                ControlsHint.Notice($"Фракция {Factions.Russian(y)}: +1 репутации за голову врага");
            }
            Debug.Log($"[Rep] фракция {Factions.Id(y)}: +1 репутации за врага {Factions.Id(_faction)}");
        }
    }

    /// <summary>
    /// B-73: тревога лагеря — при смерти бойца от руки игрока оповестить всех живых враждебных
    /// бандитов той же фракции в 25 м от пострадавшего (кроме убгающих B-66 и уже в драке с чужаком):
    /// перевести их в погоню за игроком (Hostile=true, State.Chase, _targetBandit=null), вне зависимости
    /// от скрытности/дистанции обнаружения (M24). Кулдаун 5 с на бандита. Нейтралы и чужие фракции — нет.
    /// </summary>
    private void CampAlarm(Vector3 victimPos)
    {
        if (Time.time - _lastAlarmAlert < 5f) return; // кулдаун 5 с на этого бандита

        // B-73: свой лагерь — BanditCamp.Camps той же фракции в 35 м от жертвы
        // либо лагерь, чей центр в 20 м от Home пострадавшего
        Vector3 campCenter = new Vector3(0f, 0f, 99999f);
        bool campFound = false;
        var camps = BanditCamp.Camps;
        if (camps != null)
        {
            foreach (var camp in camps)
            {
                if (camp.faction != _faction) continue;
                if (DistanceFlat(victimPos, camp.center) <= 35f || DistanceFlat(_home, camp.center) <= 20f)
                {
                    campCenter = camp.center;
                    campFound = true;
                    break;
                }
            }
        }
        if (!campFound) return; // своего лагеря рядом нет — тревога не поднимается

        // Б-73: если герой в 35 м от лагеря — оповестить соседей (иначе тревога не поднимается)
        if (_player != null && DistanceFlat(_player.position, campCenter) > 35f) return;

        _lastAlarmAlert = Time.time;

        int alerted = 0;
        foreach (var other in _all)
        {
            if (other == null || other == this) continue;
            if (other.IsDead) continue;
            if (other.IsFleeing) continue;              // B-66: раненый убегает — не оповещаем
            if (other.FightingBandit) continue;         // уже в драке с чужаком — не сбиваем его ветку
            if (other._faction != _faction) continue;   // только своя фракция
            if (!other.Hostile) continue;              // нейтралов не оповещаем
            if (DistanceFlat(other.transform.position, victimPos) > 25f) continue; // в 25 м от пострадавшего

            other.AlertToPlayer();
            alerted++;
        }

        if (alerted > 0)
            Debug.Log($"[Camp] тревога у лагеря ({victimPos.x:0},{victimPos.z:0}): оповещено {alerted} бойцов");

        // T-007: союзные подкрепления при штурме лагеря — фракции с репутацией ≥ 25,
        // враждебные фракции лагеря, шлют помощь герою
        AlliedReinforcements.NotifySiege(_faction, _player != null ? _player.position : victimPos);
    }

    /// <summary>
    /// B-73: оповещена тревога — бандит переходит в погоню за игроком без проверки дистанции
    /// обнаружения (M24) и скрытности: Hostile=true, State.Chase, _targetBandit=null, форы нет.
    /// </summary>
    public void AlertToPlayer()
    {
        if (IsDead) return;
        Hostile = true;
        _targetBandit = null;
        _state = State.Chase;
        _graceUntil = 0f; // тревога снимает форы B-21 — бандит сразу в погоне
    }

    /// <summary>Смерть: падение на бок; труп с лутом лежит минуту (B-17), затем тонет в земле и исчезает.</summary>
    private void AnimateDeath()
    {
        _deathT += Time.deltaTime;
        float t = Mathf.Clamp01(_deathT / 0.5f);
        transform.rotation = Quaternion.Euler(0f, _yaw, 90f * t);

        // B-17: обыскиваемое тело лежит дольше; без лута — прежние 3 секунды
        float rest = _corpse != null ? CorpseLoot.Lifetime : 0.6f;
        if (_deathT > rest)
            transform.position -= Vector3.up * 0.35f * Time.deltaTime;

        if (_deathT > rest + 2.4f)
            Destroy(gameObject);
    }

    /// <summary>B-8: простой лук в правой руке (2-3 сегмента + тетива).</summary>
    private void BuildBow()
    {
        if (_armPivots[0] == null) return; // тело ещё не построено

        // Найти elbow правой руки и добавить лук
        var elbow = _armPivots[0].GetChild(1); // Shoulder -> UpperArm -> Elbow
        if (elbow == null) return;

        // Лук: изогнутый сегмент (TaperedCylinder с кривизной)
        var bow = new GameObject("Bow");
        bow.transform.SetParent(elbow, false);
        bow.transform.localPosition = new Vector3(0f, -0.27f, 0.02f);
        bow.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

        // Дуга лука: цилиндр, растянутый по дуге
        var arc = ProceduralMesh.TaperedCylinder(8, 0.03f, 0.02f, 0.7f, 1);
        bow.AddComponent<MeshFilter>().sharedMesh = arc;
        bow.AddComponent<MeshRenderer>().sharedMaterial = Mat(new Color(0.35f, 0.25f, 0.15f));

        // Тетива: тонкая линия (Quad)
        var stringGo = new GameObject("String");
        stringGo.transform.SetParent(bow.transform, false);
        stringGo.transform.localPosition = new Vector3(0f, 0f, 0f);
        stringGo.transform.localScale = new Vector3(0.02f, 0.5f, 0.02f);
        stringGo.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
        stringGo.AddComponent<MeshRenderer>().sharedMaterial = Mat(new Color(0.9f, 0.9f, 0.85f));
    }

    /// <summary>
    /// T-011: строй и прикрытие — щитоносец держит фронт: если ближайший союзник своей
    /// фракции дальше 8 м, щитоносец возвращается к нему (forced target). Все бандиты
    /// прикрывают раненого союзника (HP < 30%) в 15 м — идут к нему в 3 м.
    /// T-017: без факела ночью строй рвётся — щитоносец держит 12 м вместо 8 м.
    /// </summary>
    private void TickFormation()
    {
        // T-017: без факела ночью строй рвётся — радиус 12 м вместо 8 м
        float formRadius = 8f;
        if (DayNightCycle.IsNight && TorchBearersOf(_faction) == 0) formRadius = 12f;

        // Прикрытие раненого: союзник своей фракции с HP < 30% в 15 м
        Bandit woundedAlly = null;
        float woundedDist = 15f;
        foreach (var other in _all)
        {
            if (other == this || other.IsDead || other._state == State.Dead) continue;
            if (other._faction != _faction) continue;
            if (other.Health >= 0.30f * other.HealthMax) continue;
            float d = DistanceFlat(transform.position, other.transform.position);
            if (d < woundedDist) { woundedDist = d; woundedAlly = other; }
        }

        if (_isShieldbearer)
        {
            // Щитоносец держит строй: не дальше formRadius м от ближайшего союзника.
            // Дальше — насильственная точка к союзнику; ближе — стоит на месте (forced target = своя позиция).
            Bandit nearestAlly = null;
            float nearestDist = float.MaxValue;
            foreach (var other in _all)
            {
                if (other == this || other.IsDead || other._state == State.Dead) continue;
                if (other._faction != _faction) continue;
                float d = DistanceFlat(transform.position, other.transform.position);
                if (d < nearestDist) { nearestDist = d; nearestAlly = other; }
            }
            if (nearestAlly != null && nearestDist > formRadius)
            {
                // Возвращается к строю: насильственная точка — позиция союзника
                SetForcedTarget(nearestAlly.transform.position);
            }
            else if (nearestAlly != null && nearestDist <= formRadius && _forcedTarget.HasValue)
            {
                // Строй сомкнулся — стоит на месте (forced target = своя позиция, speed=0 в Wander)
                SetForcedTarget(transform.position);
            }
        }

        // Прикрытие раненого: все идут к раненому союзнику в 3 м (если он не сам щитоносец-строитель)
        if (woundedAlly != null && woundedDist > 3f && !_isShieldbearer)
        {
            SetForcedTarget(woundedAlly.transform.position);
        }
    }

    /// <summary>
    /// T-010: аура сержанта — раз в 30 с, если рядом 2+ живых союзных бандитов своей фракции
    /// (в 15 м), +1 репутации своей фракции (до +25). Знамя поднимает дух группы.
    /// </summary>
    private float _lastSergeantAura;
    private void TickSergeantAura()
    {
        if (Time.time - _lastSergeantAura < 30f) return;
        _lastSergeantAura = Time.time;

        int allies = 0;
        foreach (var other in _all)
        {
            if (other == this || other.IsDead) continue;
            if (other._faction != _faction) continue;
            if (DistanceFlat(transform.position, other.transform.position) > 15f) continue;
            allies++;
            if (allies >= 2) break;
        }
        if (allies < 2) return;
        if (Reputation.Get(_faction) >= 25) return; // не выше +25 (как B-67)

        Reputation.Add(_faction, 1);
        Debug.Log($"[T-010] сержант {Factions.Russian(_faction)} поднял дух группы: репутация {Reputation.Get(_faction)}");
    }

    /// <summary>
    /// T-008: осадные действия героя — таран ворота (E), лестница/вышка (F).
    /// Вызывается из Update каждого бандита, но работает только если герой рядом с объектом.
    /// </summary>
    private void TickSiegeActions()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        // Таран ворота: E в 4 м от ворот
        if (Input.GetKeyDown(KeyCode.E) && CampSiege.GateCount > 0)
        {
            CampSiege.TryRamGate(player.transform.position);
        }

        // Лестница/вышка: F в 3 м от частокола/вышки
        if (Input.GetKeyDown(KeyCode.F))
        {
            // Приоритет: вышка > частокол
            if (CampSiege.TryClimbWatchtower(player.transform.position))
            {
                // Успех — выходим
            }
            else if (CampSiege.TryClimbFence(player.transform.position))
            {
                // Успех — выходим
            }
        }

        // Тикер лезания через частокол
        CampSiege.TickClimb();
        CampSiege.TickWatchtower();
    }

    /// <summary>B-12: логика спутника — следует за игроком на 2.2-3.5 м, бьёт враждебных Bandit/Wolf/Robot в 12 м от игрока.</summary>
    private void UpdateCompanion()
    {
        if (_playerTransform == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _playerTransform = p.transform;
            else return;
        }

        _attackCooldown -= Time.deltaTime;
        float dt = Time.deltaTime;

        // B-85: спутник-лекарь — тяжело раненый вне боя герой перевязывается бинтом
        // (глобальный кулдаун 8 с; условия внутри TryAidHero)
        Companion.TryAidHero();

        // B-78: спутник вне боя залечивает раны — +2 HP/с до максимума, если 5 с не получал
        // урона (в бою/сразу после урона не лечит: _lastDamageTime обновляется в TakeDamage).
        // Update спутника уходит сюда ранним возвратом (B-12), поэтому реген живёт здесь,
        // а не в основном пути Update; обычных бандитов/горожан не касается.
        if (!IsDead && _healthMax > 0f && _health > 0f && _health < _healthMax &&
            Time.time - _lastDamageTime >= 5f)
        {
            _health = Mathf.Min(_healthMax, _health + 2f * dt);
        }

        // B-48: если приказ «ждать здесь» — не двигаться к игроку (но защищаться, если атакуют)
        Vector3 moveDir = Vector3.zero;
        float speed = 0f;
        Vector3 sep = Vector3.zero;

        // T-066: модификаторы скорости от тактического приказа
        float speedMul = 1f;
        float distMul = 1f;
        if (_order == CompanionOrder.Attack) speedMul = 1.2f;
        else if (_order == CompanionOrder.Retreat) speedMul = 0.8f;
        else if (_order == CompanionOrder.Cover) distMul = 1.5f;

        if (!_waitOrder)
        {
            // T-018: роль спутника задаёт целевую позицию вокруг героя:
            // фронт — впереди по взгляду героя (3 м), тыл — сзади (3 м), стрелок — позади и дальше (6 м).
            // Без роли (обычный спутник) — держаться 2.2-3.5 м от игрока, как раньше.
            Vector3 anchor = _playerTransform.position;
            float near = 2.2f, far = 3.5f;
            if (_role == CompanionRole.Front)
            {
                anchor = _playerTransform.position + new Vector3(_playerTransform.forward.x, 0f, _playerTransform.forward.z) * 3f;
                near = 1.6f; far = 3.0f;
            }
            else if (_role == CompanionRole.Rear)
            {
                anchor = _playerTransform.position - new Vector3(_playerTransform.forward.x, 0f, _playerTransform.forward.z) * 3f;
                near = 1.6f; far = 3.0f;
            }
            else if (_role == CompanionRole.Archer)
            {
                anchor = _playerTransform.position - new Vector3(_playerTransform.forward.x, 0f, _playerTransform.forward.z) * 6f;
                near = 4.0f; far = 7.0f;
            }

            // T-066: приказ Cover → дальше от героя
            near *= distMul;
            far *= distMul;

            Vector3 toAnchor = anchor - transform.position;
            toAnchor.y = 0f;
            float dist = toAnchor.magnitude;

            if (dist > far)
            {
                // Слишком далеко — приближаемся
                moveDir = toAnchor.normalized;
                speed = 3.5f * speedMul; // T-066: приказ Attack ×1.2, Retreat ×0.8
            }
            else if (dist < near)
            {
                // Слишком близко — отступаем
                moveDir = -toAnchor.normalized;
                speed = 2.0f * speedMul; // T-066
            }

            // Расталкивание с другими спутниками, чтобы не сваливаться в кучу
            foreach (var other in Companion.Companions)
            {
                if (other == this || other == null || other.IsDead) continue;
                Vector3 d = transform.position - other.transform.position;
                d.y = 0f;
                float m = d.magnitude;
                if (m < 1.2f && m > 0.001f) sep += d / m * (1.2f - m);
            }

            // T-005: расталкивание с другими бойцами конвоя перехода
            if (_heroEscort)
            {
                foreach (var other in HeroConvoy.Convoy)
                {
                    if (other == this || other == null || other.IsDead) continue;
                    Vector3 d = transform.position - other.transform.position;
                    d.y = 0f;
                    float m = d.magnitude;
                    if (m < 1.2f && m > 0.001f) sep += d / m * (1.2f - m);
                }
            }
        }

        // Атака враждебных Bandit/Wolf/Robot в 12 м от игрока
        if (_attackCooldown <= 0f)
        {
            _attackCooldown = _isSpearman ? 1.2f * 1.35f : 1.2f; // B-60: копейщик — задержка ×1.35
            _swingT = 0f;

            // Ищем цель: враждебный Bandit, Wolf или Robot ближе 12 м от игрока
            GameObject companionTarget = FindCompanionTarget();
            if (companionTarget != null)
            {
                // Атака: урон как у бандита его уровня
                var targetBandit = companionTarget.GetComponent<Bandit>();
                var targetWolf = companionTarget.GetComponent<Wolf>();
                var targetRobot = companionTarget.GetComponent<Robot>();

                if (targetBandit != null)
                    targetBandit.TakeDamage((6f + 2f * Level) * PowerMul, transform.position);
                else if (targetWolf != null)
                    targetWolf.TakeDamage((6f + 2f * Level) * PowerMul, transform.position);
                else if (targetRobot != null)
                    targetRobot.TakeDamage((6f + 2f * Level) * PowerMul, transform.position);
            }
        }

        // Движение
        Vector3 move = moveDir * speed + sep * 2.2f;
        move *= WoundMoveMul; // T-016: рана ноги снижает скорость
        if (move.sqrMagnitude > 0.0001f)
        {
            move = Vector3.ClampMagnitude(move, 4.5f);
            transform.position += move * dt;
        }

        // Поворот к игроку или цели
        float targetYaw = _yaw;
        GameObject companionTargetForRotation = FindCompanionTarget();
        if (_attackCooldown > 0.8f && companionTargetForRotation != null)
        {
            // Атакуем — смотрим на цель
            Vector3 toTarget = companionTargetForRotation.transform.position - transform.position;
            targetYaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
        }
        else if (moveDir.sqrMagnitude > 0.0001f)
        {
            // Движемся — смотрим в сторону движения
            targetYaw = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg;
        }
        _yaw = Mathf.LerpAngle(_yaw, targetYaw, 1f - Mathf.Exp(-8f * dt));

        // Высота от земли
        if (_world == null)
        {
            var wg = FindObjectOfType<WorldGenerator>();
            if (wg != null) _world = wg;
        }
        if (_world != null)
        {
            float cx = transform.position.x;
            float cz = transform.position.z;
            transform.position = new Vector3(cx, _world.GetHeight(cx, cz), cz);
        }
        transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

        // B-72: затухание таймера замаха у спутника (урон мгновенный — только анимация;
        // ProcessSwing у спутника не вызывается, Update завершается раньше)
        if (_swingT >= 0f)
        {
            _swingT += dt;
            if (_swingT >= _swingDur) _swingT = -1f;
        }

        Animate(speed, dt);
    }

    /// <summary>B-12: найти цель для спутника — враждебный Bandit/Wolf/Robot в 12 м от игрока.</summary>
    private GameObject FindCompanionTarget()
    {
        if (_playerTransform == null) return null;

        // Ищем ближайшего врага в 12 м от игрока
        GameObject best = null;
        float bestDist = 12f;

        // Bandit (враждебные, не спутники)
        foreach (var b in FindObjectsOfType<Bandit>())
        {
            if (b == this || b.IsDead || b.IsCompanion || !b.Hostile) continue;
            float d = DistanceFlat(b.transform.position, _playerTransform.position);
            if (d < bestDist) { bestDist = d; best = b.gameObject; }
        }

        // Wolf
        foreach (var w in FindObjectsOfType<Wolf>())
        {
            if (w.IsDead) continue;
            float d = DistanceFlat(w.transform.position, _playerTransform.position);
            if (d < bestDist) { bestDist = d; best = w.gameObject; }
        }

        // Robot
        foreach (var r in FindObjectsOfType<Robot>())
        {
            if (r.IsDead) continue;
            float d = DistanceFlat(r.transform.position, _playerTransform.position);
            if (d < bestDist) { bestDist = d; best = r.gameObject; }
        }

        return best;
    }

    private static float DistanceFlat(Vector3 a, Vector3 b)
    {
        return new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}