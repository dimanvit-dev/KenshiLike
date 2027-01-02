using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Робот заброшенных руин: древняя машина-страж, уровень 1..20.
/// Три типа: скаут (лёгкий и быстрый), страж (базовый) и титан (тяжёлый, много HP).
/// Механический гуманоид из процедурных примитивов: серый металл, ржавые заплаты,
/// светящийся визор и тяжёлый клинок вместо правой кисти.
/// ИИ проще бандитского: патрулирует свои руины, при подходе игрока (18-24 м) идёт
/// в атаку, бьёт с задержкой; дальше 55 м от дома не уходит и возвращается.
/// Убийство даёт уровень игрока, металлолом и золото; на высоких уровнях — снаряжение.
/// </summary>
public class Robot : MonoBehaviour
{
    /// <summary>Тип машины: от него зависят HP, урон, скорость и силуэт.</summary>
    public enum RobotKind { Scout, Soldier, Titan }

    public int Level { get; private set; }
    public RobotKind Kind { get; private set; } = RobotKind.Soldier;
    public bool IsDead { get; private set; }
    public bool IsBoss => _isBoss;

    /// <summary>Сколько роботов уничтожено игроком (HUD/диагностика).</summary>
    public static int KillCount => GameProgress.RobotsKilled;

    /// <summary>Сколько энергозарядов выпущено (диагностика).</summary>
    public static int BoltsFired { get; private set; }

    /// <summary>Число живых роботов (для [DIAG] и директора населения).</summary>
    public static int AliveCount
    {
        get
        {
            int n = 0;
            foreach (var r in FindObjectsOfType<Robot>()) if (!r.IsDead) n++;
            return n;
        }
    }

    // Для спавна: жёстко задать уровень и тип следующему роботу
    private static int _forcedLevel = -1;
    private static RobotKind? _forcedKind;
    private static bool _forcedBoss;
    public static void ForceNextLevel(int lvl) { _forcedLevel = lvl; }
    public static void ForceNextKind(RobotKind kind) { _forcedKind = kind; }
    public static void ForceNextBoss() { _forcedBoss = true; }

    // B-70: кулдаун звука RobotZap при получении урона (чтобы не спамить)
    private static float _lastZapSound = -999f;

    private enum State { Wander, Chase, Dead }

    private static readonly Dictionary<Color, Material> _materials = new Dictionary<Color, Material>();
    private static readonly Dictionary<Color, Material> _glowMaterials = new Dictionary<Color, Material>();
    private Material _eyeMat;

    private static readonly Color Hull = new Color(0.52f, 0.55f, 0.58f);
    private static readonly Color HullDark = new Color(0.30f, 0.32f, 0.35f);
    private static readonly Color Rust = new Color(0.42f, 0.24f, 0.14f);
    private static readonly Color Steel = new Color(0.70f, 0.73f, 0.78f);
    private static readonly Color Piston = new Color(0.24f, 0.25f, 0.27f);
    private static readonly Color Gold = new Color(0.85f, 0.68f, 0.22f);

    private const float Leash = 55f;

    private float _aggroRadius = 20f;
    private float _attackRange = 2.2f;
    private float _attackDelay = 1.5f;
    private float _moveSpeed = 3.1f;
    private float _damage = 10f;
    private float _bodyScale = 1.12f;
    private bool _isBoss;

    // M25 (Agent A): «дикий» — заспавнен SpawnDirector; только таких можно выгружать вдали (> 260 м).
    // Роботы фортов-руин (POI) и Страж руин не «дикие» и вдали не исчезают.
    private bool _wild;
    public bool IsWild => _wild;
    public void SetWild(bool on) { _wild = on; }

    private State _state = State.Wander;

    // M19-2: реакция на нокаут/смерть героя и фора после подъёма
    private static bool _wasDowned;
    private static float _graceUntil;
    private Vector3 _spawnPos;
    private Vector3 _home = new Vector3(0f, 0f, 99999f);
    private bool _hasHome;
    private float _homeRadius = 16f;
    private WorldGenerator _world;
    private Transform _player;
    private SwordCombat _playerCombat;

    private float _health;
    private float _healthMax;
    private float _attackCooldown;
    private float _pendingHit = -1f;
    private float _wanderTimer;
    private Vector3 _wanderTarget;
    private float _legPhase;
    private float _yaw;
    private float _stagger;
    private float _deathT = -1f;
    private float _swingT = -1f;
    private float _sparkTimer;
    private GameObject _telegraph;
    private float _telegraphOff;
    private float _rangedCooldown = 1.5f;
    private float _waveCooldown = 6f;   // только у Стража руин: ударная волна
    private float _waveCharge;

    private readonly Transform[] _hipPivots = new Transform[2];
    private readonly Transform[] _armPivots = new Transform[2];
    // M42: шарнирный риг — колени, локти, торс, голова
    private readonly Transform[] _kneePivots = new Transform[2];
    private readonly Transform[] _elbowPivots = new Transform[2];
    private Transform _torsoPivot, _headPivot;
    private float _animTime, _idleSeed;

    private void Awake()
    {
        _spawnPos = transform.position;
        Level = _forcedLevel > 0 ? Mathf.Clamp(_forcedLevel, 1, 20) : Random.Range(1, 21);
        _forcedLevel = -1;

        Kind = _forcedKind ?? RollKind(Level);
        _forcedKind = null;

        _isBoss = _forcedBoss;
        _forcedBoss = false;
        if (_isBoss)
        {
            Kind = RobotKind.Titan;   // страж руин — усиленный титан 20-го уровня
            Level = 20;
        }

        ConfigureStats();
        _health = _healthMax;
        _yaw = Random.Range(0f, 360f);
        Build();
    }

    /// <summary>Тип по уровню: у края руин — скауты, в глубине — титаны.</summary>
    private static RobotKind RollKind(int level)
    {
        float t = Mathf.InverseLerp(1f, 20f, level);
        float titan = Mathf.Lerp(0.05f, 0.5f, t);
        float scout = Mathf.Lerp(0.5f, 0.08f, t);
        float r = Random.value;
        if (r < scout) return RobotKind.Scout;
        if (r < scout + titan) return RobotKind.Titan;
        return RobotKind.Soldier;
    }

    /// <summary>Боевые характеристики по типу и уровню (босс — усиленный титан).</summary>
    private void ConfigureStats()
    {
        switch (Kind)
        {
            case RobotKind.Scout:
                _healthMax = 40f + 18f * Level;
                _damage = 4f + 1.1f * Level;
                _moveSpeed = 3.8f;
                _aggroRadius = 24f;
                _attackRange = 2.0f;
                _attackDelay = 1.2f;
                _bodyScale = 0.92f;
                break;
            case RobotKind.Titan:
                _healthMax = 110f + 44f * Level;
                _damage = 8f + 2.1f * Level;
                _moveSpeed = 2.4f;
                _aggroRadius = 18f;
                _attackRange = 2.7f;
                _attackDelay = 2.0f;
                _bodyScale = 1.4f;
                break;
            default: // страж
                _healthMax = 60f + 30f * Level;
                _damage = 5f + 1.6f * Level;
                _moveSpeed = 3.1f;
                _aggroRadius = 20f;
                _attackRange = 2.2f;
                _attackDelay = 1.5f;
                _bodyScale = 1.12f;
                break;
        }

        if (_isBoss)
        {
            _healthMax *= 1.6f;
            _damage *= 1.3f;
            _bodyScale *= 1.18f;
            _aggroRadius += 4f;
        }
    }

    /// <summary>Русское имя типа — для уведомлений и логов.</summary>
    public string KindName
    {
        get
        {
            if (_isBoss) return "Страж руин";
            switch (Kind)
            {
                case RobotKind.Scout: return "Робот-скаут";
                case RobotKind.Titan: return "Робот-титан";
                default: return "Робот-страж";
            }
        }
    }

    /// <summary>Дом/руины, которые робот охраняет (бродячий режим не уходит дальше радиуса).</summary>
    public void SetHome(Vector3 center, float radius)
    {
        _home = center;
        _homeRadius = radius;
        _hasHome = true;
    }

    private static Material Mat(Color c)
    {
        Material m;
        if (!_materials.TryGetValue(c, out m))
        {
            m = GameShaders.CreateCharacterMaterial(c, 1f);
            _materials[c] = m;
        }
        return m;
    }

    private static Material GlowMaterial(Color c)
    {
        Material m;
        if (!_glowMaterials.TryGetValue(c, out m))
        {
            m = GameShaders.CreateUnlitMaterial(c);
            _glowMaterials[c] = m;
        }
        return m;
    }

    private GameObject Part(string name, Transform parent, Vector3 pos, Vector3 scale,
                            PrimitiveType type, Color color, Quaternion rot = default)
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

    /// <summary>Светящаяся деталь (unlit): визор, ядро, лампы.</summary>
    private GameObject GlowPart(string name, Transform parent, Vector3 pos, Vector3 scale, Quaternion rot = default)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        GameShaders.EnsureWhiteVertexColors(go.GetComponent<MeshFilter>().sharedMesh);
        go.GetComponent<MeshRenderer>().sharedMaterial = _eyeMat;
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
        // Корпус масштабируется по типу: скаут ниже человека, титан — заметно крупнее
        var bodyGo = new GameObject("Body");
        bodyGo.transform.SetParent(transform, false);
        bodyGo.transform.localScale = new Vector3(_bodyScale * 1.03f, _bodyScale, _bodyScale * 1.03f);
        var root = bodyGo.transform;
        _idleSeed = transform.position.x * 0.37f + transform.position.z * 0.73f;
        _torsoPivot = Empty("TorsoPivot", root, new Vector3(0f, 0.86f, 0f)).transform;

        // Силуэт и цвет по типу: скаут светлый, титан тёмный и ржавый
        Color hull;
        switch (Kind)
        {
            case RobotKind.Scout: hull = Color.Lerp(Hull, Steel, 0.35f); break;
            case RobotKind.Titan: hull = Color.Lerp(Hull, Rust, 0.28f) * 0.9f; break;
            default: hull = Random.value < 0.5f ? Hull : Color.Lerp(Hull, HullDark, 0.35f); break;
        }
        _eyeMat = GlowMaterial(Kind == RobotKind.Scout ? new Color(1f, 0.82f, 0.25f)
                              : Kind == RobotKind.Titan ? new Color(1f, 0.18f, 0.10f)
                              : new Color(1f, 0.34f, 0.12f));

        // Торс: бронеплита, ржавые заплаты, светящееся ядро
        Part("Chest", root, new Vector3(0f, 1.16f, 0f), new Vector3(0.46f, 0.52f, 0.30f), PrimitiveType.Cube, hull);
        Part("Backpack", root, new Vector3(0f, 1.20f, -0.20f), new Vector3(0.34f, 0.40f, 0.14f), PrimitiveType.Cube, HullDark);
        Part("RustPatchL", root, new Vector3(0.17f, 1.03f, 0.16f), new Vector3(0.14f, 0.20f, 0.02f), PrimitiveType.Cube, Rust);
        Part("RustPatchR", root, new Vector3(-0.14f, 1.28f, 0.16f), new Vector3(0.12f, 0.10f, 0.02f), PrimitiveType.Cube, Rust * 0.9f);
        GlowPart("Core", root, new Vector3(0f, 1.14f, 0.16f), new Vector3(0.11f, 0.11f, 0.02f));
        Part("Waist", root, new Vector3(0f, 0.88f, 0f), new Vector3(0.30f, 0.16f, 0.24f), PrimitiveType.Cube, Piston);

        // Шея и вентиляционные трубы на спине — плотнее силуэт
        Part("Neck", root, new Vector3(0f, 1.47f, 0f), new Vector3(0.16f, 0.10f, 0.16f), PrimitiveType.Cylinder, Piston);
        Part("ExhaustL", root, new Vector3(0.13f, 1.52f, -0.23f), new Vector3(0.05f, 0.22f, 0.05f), PrimitiveType.Cylinder, Piston, Quaternion.Euler(-12f, 0f, 0f));
        Part("ExhaustR", root, new Vector3(-0.13f, 1.52f, -0.23f), new Vector3(0.05f, 0.22f, 0.05f), PrimitiveType.Cylinder, Piston, Quaternion.Euler(-12f, 0f, 0f));

        // Голова: шлем-коробка, визор, антенна с огоньком (M42: на отдельном пивоте у шеи)
        int headStart = root.childCount;
        Part("Head", root, new Vector3(0f, 1.64f, 0f), new Vector3(0.27f, 0.25f, 0.25f), PrimitiveType.Cube, HullDark);
        Part("Jaw", root, new Vector3(0f, 1.52f, 0.02f), new Vector3(0.22f, 0.08f, 0.22f), PrimitiveType.Cube, Piston);
        GlowPart("Visor", root, new Vector3(0f, 1.68f, 0.135f), new Vector3(0.19f, 0.055f, 0.02f));
        _telegraph = GlowPart("VisorFlash", root, new Vector3(0f, 1.68f, 0.155f), new Vector3(0.30f, 0.12f, 0.02f));
        _telegraph.SetActive(false);   // вспыхивает перед ударом — видно замах
        Part("Antenna", root, new Vector3(0.09f, 1.86f, -0.04f), new Vector3(0.02f, 0.20f, 0.02f), PrimitiveType.Cylinder, Piston);
        GlowPart("AntennaTip", root, new Vector3(0.09f, 1.97f, -0.04f), Vector3.one * 0.05f);
        Part("SensorL", root, new Vector3(0.155f, 1.66f, 0f), new Vector3(0.045f, 0.11f, 0.12f), PrimitiveType.Cube, Rust);
        Part("SensorR", root, new Vector3(-0.155f, 1.66f, 0f), new Vector3(0.045f, 0.11f, 0.12f), PrimitiveType.Cube, Rust);
        {
            int headCount = root.childCount - headStart;
            var headKids = new List<Transform>(headCount);
            for (int c = 0; c < headCount; c++) headKids.Add(root.GetChild(headStart + c));
            _headPivot = Empty("HeadPivot", root, new Vector3(0f, 1.48f, 0f)).transform;
            foreach (var hk in headKids) hk.SetParent(_headPivot, true);
        }

        // Плечи-наплечники
        Part("PauldronL", root, new Vector3(0.29f, 1.41f, 0f), new Vector3(0.18f, 0.12f, 0.24f), PrimitiveType.Cube, hull);
        Part("PauldronR", root, new Vector3(-0.29f, 1.41f, 0f), new Vector3(0.18f, 0.12f, 0.24f), PrimitiveType.Cube, hull);

        // Особые детали типа: у титана — вторая плита и шипы, у скаута — гребень-плавник
        if (Kind == RobotKind.Titan)
        {
            Part("TitanPlate", root, new Vector3(0f, 1.16f, 0.165f), new Vector3(0.36f, 0.40f, 0.03f), PrimitiveType.Cube, HullDark);
            Part("TitanSpikeL", root, new Vector3(0.32f, 1.52f, 0f), new Vector3(0.08f, 0.24f, 0.08f), PrimitiveType.Cylinder, Rust, Quaternion.Euler(0f, 0f, -16f));
            Part("TitanSpikeR", root, new Vector3(-0.32f, 1.52f, 0f), new Vector3(0.08f, 0.24f, 0.08f), PrimitiveType.Cylinder, Rust, Quaternion.Euler(0f, 0f, 16f));
        }
        else if (Kind == RobotKind.Scout)
        {
            Part("ScoutFin", root, new Vector3(0f, 1.82f, -0.09f), new Vector3(0.03f, 0.16f, 0.12f), PrimitiveType.Cube, Steel);
        }

        // Страж руин: золотая корона из шипов и кольца на плечах — видно издалека
        if (_isBoss)
        {
            Part("BossCrownMid", root, new Vector3(0f, 1.99f, 0f), new Vector3(0.05f, 0.26f, 0.05f), PrimitiveType.Cylinder, Gold);
            Part("BossCrownL", root, new Vector3(0.12f, 1.94f, 0f), new Vector3(0.04f, 0.18f, 0.04f), PrimitiveType.Cylinder, Gold, Quaternion.Euler(0f, 0f, -20f));
            Part("BossCrownR", root, new Vector3(-0.12f, 1.94f, 0f), new Vector3(0.04f, 0.18f, 0.04f), PrimitiveType.Cylinder, Gold, Quaternion.Euler(0f, 0f, 20f));
            Part("BossRingL", root, new Vector3(0.30f, 1.41f, 0f), new Vector3(0.22f, 0.16f, 0.28f), PrimitiveType.Cube, Gold * 0.85f);
            Part("BossRingR", root, new Vector3(-0.30f, 1.41f, 0f), new Vector3(0.22f, 0.16f, 0.28f), PrimitiveType.Cube, Gold * 0.85f);
        }

        // Уровень и здоровье над головой (вне масштабированного тела)
        float labelY = 2.18f * _bodyScale;
        var labelGo = new GameObject("LevelLabel");
        labelGo.transform.SetParent(transform, false);
        labelGo.transform.localPosition = new Vector3(0f, labelY, 0f);
        var levelLabel = labelGo.AddComponent<LevelLabel>();
        levelLabel.SetLevel(Level);
        levelLabel.SetRelation(UnitRelation.Enemy);      // M46: роботы — враги (красные)

        var hbGo = new GameObject("HealthBar");
        hbGo.transform.SetParent(transform, false);
        hbGo.transform.localPosition = new Vector3(0f, labelY + 0.38f, 0f);
        var hb = hbGo.AddComponent<HealthBar>();
        hb.Init(_healthMax, () => Health);
        hb.SetRelation(UnitRelation.Enemy);

        // Руки: плечо -> локоть -> кисть; в правой — клинок
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? 0.26f : -0.26f;
            var shoulder = Empty("Shoulder" + i, root, new Vector3(x, 1.40f, 0f)).transform;
            _armPivots[i] = shoulder;

            Limb("UpperArm" + i, shoulder, 0.30f, 0.055f, Piston);
            var elbow = Empty("Elbow" + i, shoulder, new Vector3(0f, -0.30f, 0f)).transform;
            _elbowPivots[i] = elbow;
            Limb("Forearm" + i, elbow, 0.28f, 0.05f, hull);
            Part("ElbowJoint" + i, elbow, Vector3.zero, new Vector3(0.13f, 0.12f, 0.13f), PrimitiveType.Cube, Rust);
            Part("Hand" + i, elbow, new Vector3(0f, -0.29f, 0f), new Vector3(0.08f, 0.09f, 0.07f), PrimitiveType.Cube, Piston);

            if (i == 0) // клинок в правой руке
            {
                var weapon = new GameObject("Blade");
                weapon.transform.SetParent(elbow, false);
                weapon.transform.localPosition = new Vector3(0f, -0.30f, 0.04f);
                weapon.transform.localRotation = Quaternion.Euler(95f, 0f, 0f);

                var blade = new GameObject("BladeSteel");
                blade.transform.SetParent(weapon.transform, false);
                blade.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(4, 0.075f, 0.02f, 1.05f, 1);
                blade.AddComponent<MeshRenderer>().sharedMaterial = Mat(Steel);
                blade.transform.localPosition = new Vector3(0f, -0.55f, 0f);

                var guard = new GameObject("BladeGuard");
                guard.transform.SetParent(weapon.transform, false);
                guard.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
                guard.AddComponent<MeshRenderer>().sharedMaterial = Mat(Rust);
                guard.transform.localPosition = new Vector3(0f, -0.03f, 0f);
                guard.transform.localScale = new Vector3(0.16f, 0.05f, 0.16f);
            }
        }

        // Ноги: поршни, колени на пивотах, голеностопы и ступни (M42)
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? 0.12f : -0.12f;
            var hip = Empty("HipPivot" + i, root, new Vector3(x, 0.84f, 0f)).transform;
            _hipPivots[i] = hip;

            Limb("Thigh" + i, hip, 0.42f, 0.075f, Piston);
            var knee = Empty("Knee" + i, hip, new Vector3(0f, -0.42f, 0f)).transform;
            _kneePivots[i] = knee;
            Limb("Shin" + i, knee, 0.42f, 0.065f, hull);
            Part("KneeCap" + i, knee, new Vector3(0f, 0f, 0.045f), new Vector3(0.15f, 0.13f, 0.14f), PrimitiveType.Cube, Rust);
            var ankle = Empty("Ankle" + i, knee, new Vector3(0f, -0.42f, 0f)).transform;
            Part("Foot" + i, ankle, new Vector3(0f, -0.04f, 0.06f), new Vector3(0.13f, 0.09f, 0.26f), PrimitiveType.Cube, HullDark);
            Part("Toe" + i, ankle, new Vector3(0f, -0.065f, 0.19f), new Vector3(0.14f, 0.05f, 0.07f), PrimitiveType.Cube, Steel);
        }

        // M42: всё, кроме ног, переезжает под торс — наклон, покачивание, скрутка, отдача
        var torsoKids = new List<Transform>();
        for (int c = 0; c < root.childCount; c++)
        {
            Transform ch = root.GetChild(c);
            if (ch == _torsoPivot || ch == _hipPivots[0] || ch == _hipPivots[1]) continue;
            torsoKids.Add(ch);
        }
        foreach (var ch in torsoKids) ch.SetParent(_torsoPivot, true);
    }

    private void Update()
    {
        if (_state == State.Dead)
        {
            AnimateDeath();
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

        float dt = Time.deltaTime;
        _attackCooldown -= dt;
        _rangedCooldown -= dt;
        _stagger -= dt;

        // Вспышка визора после выстрела гаснет сама
        if (_telegraphOff > 0f)
        {
            _telegraphOff -= dt;
            if (_telegraphOff <= 0f && _telegraph != null) _telegraph.SetActive(false);
        }

        float dist = _player != null ? DistanceFlat(transform.position, _player.position) : 999f;
        bool inLeash = !_hasHome || DistanceFlat(transform.position, _home) < Leash;

        // M19-2: герой без сознания или мёртв — роботы теряют интерес и расходятся,
        // а после подъёма дают фору, чтобы нокаут не превращался в добивание.
        bool heroOut = Knockout.IsDowned || ControlsHint.IsGameOver;
        if (heroOut)
        {
            _wasDowned = true;
            if (_state == State.Chase)
            {
                _state = State.Wander;
                _wanderTimer = 0.1f;
            }
        }
        else if (_wasDowned)
        {
            _wasDowned = false;
            _graceUntil = Time.time + 12f;
            Debug.Log("[AI] интерес к герою потерян (роботы)");
        }
        bool grace = Time.time < _graceUntil;

        // Страж руин копит энергию и бьёт ударной волной по площади
        if (_isBoss && _state != State.Dead)
        {
            _waveCooldown -= dt;
            if (_waveCharge <= 0f && _waveCooldown <= 0f && dist < 10f && !ControlsHint.IsGameOver && !Knockout.IsDowned)
            {
                _waveCooldown = Random.Range(7f, 9f);
                _waveCharge = 0.8f;
                ControlsHint.Notice("Страж руин копит энергию!");
                if (_telegraph != null) _telegraph.SetActive(true);
            }
            if (_waveCharge > 0f)
            {
                _waveCharge -= dt;
                if (_waveCharge <= 0f)
                {
                    Shockwave();
                    if (_telegraph != null) _telegraph.SetActive(false);
                }
            }
        }

        // M24 (Agent A): в скрытности роботы замечают героя только вблизи
        // B-50: пыльная буря снижает аггро (×0.6)
        float aggro = Stealth.DetectRange(_aggroRadius * DayNightCycle.StormMul, transform);
        if (!heroOut && !grace && dist < aggro && inLeash) _state = State.Chase;
        else if (_state == State.Chase && (heroOut || grace || dist > _aggroRadius * 1.8f || !inLeash)) _state = State.Wander;

        Vector3 moveDir = Vector3.zero;
        float speed = 0f;

        if (_state == State.Wander)
        {
            _wanderTimer -= dt;
            if (_wanderTimer <= 0f)
            {
                _wanderTimer = Random.Range(2.5f, 5f);
                Vector3 center = _hasHome ? _home : _spawnPos;
                float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float r = Random.Range(2f, _homeRadius);
                _wanderTarget = center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            }
            Vector3 to = _wanderTarget - transform.position;
            to.y = 0f;
            if (to.magnitude > 0.9f)
            {
                moveDir = to.normalized;
                speed = _moveSpeed * 0.4f;
            }
        }
        else if (_player != null)
        {
            Vector3 to = _player.position - transform.position;
            to.y = 0f;
            if (to.magnitude > _attackRange * 0.85f)
            {
                moveDir = to.normalized;
                speed = _moveSpeed;
            }
            if (to.magnitude <= _attackRange && _attackCooldown <= 0f)
            {
                _attackCooldown = _attackDelay;
                _swingT = 0f;
                _pendingHit = 0.3f;
                if (_telegraph != null) _telegraph.SetActive(true);
            }

            // Скауты стреляют энергозарядом с дистанции — ближний бой им не обязателен
            if (Kind == RobotKind.Scout && _rangedCooldown <= 0f &&
                to.magnitude > 4.5f && to.magnitude < 19f)
            {
                _rangedCooldown = Random.Range(2.4f, 3.6f);
                FireBolt();
            }
        }

        // Попадание приходит в середине замаха клинка
        if (_pendingHit > 0f)
        {
            _pendingHit -= dt;
            if (_pendingHit <= 0f)
            {
                _pendingHit = -1f;
                if (_telegraph != null) _telegraph.SetActive(false);
                if (_player != null && !heroOut && !Knockout.IsDowned &&
                    DistanceFlat(transform.position, _player.position) <= _attackRange + 0.9f)
                    HitPlayer();
            }
        }

        if (moveDir.sqrMagnitude > 0.0001f && _stagger <= 0f && _waveCharge <= 0f)
        {
            Vector3 np = transform.position + moveDir * speed * dt;
            transform.position = new Vector3(np.x, _world.GetHeight(np.x, np.z), np.z);
            float targetYaw = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg;
            _yaw = Mathf.LerpAngle(_yaw, targetYaw, 1f - Mathf.Exp(-10f * dt));
        }

        transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        Animate(speed, dt);
    }

    private void HitPlayer()
    {
        if (_playerCombat == null && _player != null)
            _playerCombat = _player.GetComponent<SwordCombat>();
        if (_playerCombat != null)
            _playerCombat.TakeDamage(_damage, gameObject);
        ThirdPersonCamera.Shake(0.07f);
        GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.Hit, 0.5f, 0.7f);
        GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.RobotZap, 0.45f, Random.Range(0.85f, 1.0f)); // B-70: звук энергетического удара
    }

    /// <summary>Выстрел энергозарядом из визора: чуть слабее удара клинком.</summary>
    private void FireBolt()
    {
        if (_player == null || _world == null) return;

        Vector3 origin = transform.position + Vector3.up * (1.68f * _bodyScale) + transform.forward * 0.45f;
        Vector3 target = _player.position + Vector3.up * 1.0f;
        Vector3 dir = target - origin;
        if (dir.sqrMagnitude < 0.0001f) return;

        RobotBolt.Spawn(origin, dir, _damage * 0.8f, _world);
        BoltsFired++;
        GameAudio.PlayAt(origin, GameAudio.Hit, 0.35f, 1.8f);

        if (_telegraph != null)
        {
            _telegraph.SetActive(true);
            _telegraphOff = 0.18f;
        }
    }

    /// <summary>Ударная волна Стража руин: урон по площади, отброс и кольцо искр.</summary>
    private void Shockwave()
    {
        if (_playerCombat == null && _player != null)
            _playerCombat = _player.GetComponent<SwordCombat>();

        Debug.Log($"[Robots] Страж руин: ударная волна (HP игрока до удара {(_playerCombat != null ? _playerCombat.Health : -1):0})");
        if (_player != null && DistanceFlat(transform.position, _player.position) <= 9f)
        {
            if (_playerCombat == null) _playerCombat = _player.GetComponent<SwordCombat>();
            if (_playerCombat != null && _playerCombat.Health > 0f)
            {
                _playerCombat.TakeDamage(_damage * 1.6f, gameObject);
                Vector3 push = _player.position - transform.position;
                push.y = 0f;
                if (push.sqrMagnitude > 0.001f) _player.position += push.normalized * 1.6f;
            }
            ThirdPersonCamera.Shake(0.35f);
            ControlsHint.Notice("Страж руин: ударная волна!");
        }

        // Кольцо искр по радиусу удара
        for (int i = 0; i < 12; i++)
        {
            float a = i / 12f * Mathf.PI * 2f;
            Vector3 p = transform.position + new Vector3(Mathf.Cos(a) * 6f, 0.7f, Mathf.Sin(a) * 6f);
            BloodFX.Burst(p, new Color(1f, 0.55f, 0.2f), 4, 1.6f);
        }
        GameAudio.PlayAt(transform.position, GameAudio.Thud, 1f, 0.55f);
    }

    private void Animate(float speed, float dt)
    {
        _animTime += dt;
        float gait = Mathf.Clamp01(speed / (Kind == RobotKind.Titan ? 2.6f : 3.6f));
        _legPhase += speed * dt * (2.2f + 0.5f * gait);
        float s = Mathf.Sin(_legPhase);
        float c = Mathf.Cos(_legPhase);
        float idle = 1f - gait;
        float amp = gait > 0.01f ? Mathf.Lerp(9f, 30f, gait) : 0f;

        // M42: тяжёлый шаг — бедро, колено на маховой фазе, лёгкий подгиб опорной ноги
        if (_hipPivots[0] != null) _hipPivots[0].localRotation = Quaternion.Euler(s * amp, 0f, 0f);
        if (_hipPivots[1] != null) _hipPivots[1].localRotation = Quaternion.Euler(-s * amp, 0f, 0f);
        float kneeAmp = Mathf.Lerp(18f, 48f, gait);
        if (_kneePivots[0] != null) _kneePivots[0].localRotation = Quaternion.Euler(Mathf.Max(0f, -c) * kneeAmp + 5f * gait + 2f, 0f, 0f);
        if (_kneePivots[1] != null) _kneePivots[1].localRotation = Quaternion.Euler(Mathf.Max(0f, c) * kneeAmp + 5f * gait + 2f, 0f, 0f);

        float armAmp = amp * 0.7f;
        if (_armPivots[0] != null) _armPivots[0].localRotation = Quaternion.Euler(-s * armAmp, 0f, -5f);
        if (_armPivots[1] != null) _armPivots[1].localRotation = Quaternion.Euler(s * armAmp, 0f, 5f);
        float bend = Mathf.Lerp(8f, 24f, gait);
        if (_elbowPivots[0] != null) _elbowPivots[0].localRotation = Quaternion.Euler(-bend, 0f, 0f);
        if (_elbowPivots[1] != null) _elbowPivots[1].localRotation = Quaternion.Euler(-bend, 0f, 0f);

        // M42: корпус — тяжёлое покачивание, скрутка, отдача от оглушения, заряд волны; голова сканирует
        float stagger = Mathf.Clamp01(_stagger / 0.25f);
        float charge = Mathf.Clamp01(_waveCharge / 0.8f);
        float idleScan = Mathf.Sin(_animTime * 0.7f + _idleSeed) * idle;
        if (_torsoPivot != null)
        {
            _torsoPivot.localRotation = Quaternion.Euler(
                3f * gait + Mathf.Abs(s) * 1.8f * gait + charge * 8f - stagger * 12f,
                -s * 4.5f * gait + idleScan * 5f,
                s * 2.6f * gait - stagger * 9f);
            Vector3 tp = _torsoPivot.localPosition;
            tp.y = 0.86f + Mathf.Abs(s) * Mathf.Lerp(0.012f, 0.04f, gait) - 0.02f * gait - stagger * 0.02f - charge * 0.05f;
            _torsoPivot.localPosition = tp;
        }
        if (_headPivot != null)
            _headPivot.localRotation = Quaternion.Euler(
                Mathf.Sin(_legPhase * 2f) * 1.5f * gait + charge * 6f + stagger * 10f,
                Mathf.Sin(_animTime * 0.9f + _idleSeed) * 14f * idle + s * 3f * gait,
                0f);

        if (_swingT >= 0f)
        {
            _swingT += dt;
            float t = _swingT / 0.45f;
            if (t >= 1f) _swingT = -1f;
            else
            {
                // M42: замах корпусом и вторым плечом — удар клинком получает вес
                float arc = Mathf.Sin(t * Mathf.PI);
                if (_armPivots[0] != null)
                    _armPivots[0].localRotation = Quaternion.Euler(-arc * 120f, 0f, -6f);
                if (_elbowPivots[0] != null)
                    _elbowPivots[0].localRotation = Quaternion.Euler(-Mathf.Lerp(10f, 30f, arc), 0f, 0f);
                if (_torsoPivot != null)
                    _torsoPivot.localRotation = Quaternion.Euler(arc * 14f, -arc * 12f, 0f);
                if (_headPivot != null)
                    _headPivot.localRotation = Quaternion.Euler(-arc * 6f, arc * 6f, 0f);
            }
        }
    }

    public float Health => Mathf.Max(0f, _health);
    public float MaxHealth => _healthMax;

    /// <summary>Оглушение от парирования: машина на миг теряет равновесие.</summary>
    public void Stagger(float seconds) => _stagger = Mathf.Max(_stagger, seconds);

    /// <summary>
    /// Урон роботу: искры вместо крови, короткое оглушение, отброс.
    /// killedByPlayer отделяет убийство игроком (уровень, металлолом) от прочих причин.
    /// </summary>
    public void TakeDamage(float amount, Vector3 fromPos = default, bool killedByPlayer = false)
    {
        if (_state == State.Dead) return;
        _health -= amount;

        // B-70: звук энергетического повреждения, кулдаун 0.15 с
        if (Time.time - _lastZapSound >= 0.15f)
        {
            _lastZapSound = Time.time;
            GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.RobotZap, 0.35f, Random.Range(1.0f, 1.15f));
        }

        if (fromPos != Vector3.zero)
        {
            Vector3 kb = transform.position - fromPos;
            kb.y = 0f;
            if (kb.sqrMagnitude > 0.0001f)
                transform.position += kb.normalized * 0.2f;
        }
        _stagger = 0.18f;
        Sparks(7);

        if (_health <= 0f)
        {
            _state = State.Dead;
            IsDead = true;

            if (killedByPlayer)
            {
                GameProgress.RobotsKilled++;
                GameProgress.OnRobotKilled(Level, _isBoss); // M30: опыт по уровню (Страж руин ×2)
                Inventory.Add("железо", Random.Range(2, 5), false);
                Inventory.Add("золото", Random.Range(2, 9), false);

                if (_isBoss)
                {
                    GameProgress.BossKilled = true;
                    int gold = 220 + Level * 15;
                    Inventory.Add("золото", gold, false);
                    if (Equipment.UnlockWeapon("guardian_blade"))
                        ControlsHint.Notice($"Страж руин повержен: клинок стража и {gold} золота в рюкзаке");
                    else
                        ControlsHint.Notice($"Страж руин повержен: {gold} золота в рюкзаке");
                }
                else if (Level >= 8)
                {
                    string weaponId, armorId;
                    Equipment.RollLoot(Level, out weaponId, out armorId);
                    if (weaponId != null && Equipment.UnlockWeapon(weaponId))
                        ControlsHint.Notice($"{KindName} ур. {Level} уничтожен: {Equipment.WeaponName(weaponId)} в рюкзаке");
                    else
                        ControlsHint.Notice($"{KindName} ур. {Level} уничтожен: +1 уровень, металлолом");
                }
                else
                {
                    ControlsHint.Notice($"{KindName} ур. {Level} уничтожен: +1 уровень, металлолом");
                }
            }
            else
            {
                Debug.Log($"[Robots] {KindName} ур. {Level} уничтожен без участия игрока");
            }

            if (_telegraph != null) _telegraph.SetActive(false);

            GameAudio.PlayAt(transform.position, GameAudio.Thud, 0.9f, 0.75f);
            Sparks(24);
            _deathT = 0f;
            _sparkTimer = 0.35f;

            // Метки над мёртвым роботом не нужны: тело уходит под землю, а полоска
            // здоровья осталась бы висеть в воздухе
            foreach (var hb in GetComponentsInChildren<HealthBar>()) hb.gameObject.SetActive(false);
            foreach (var ll in GetComponentsInChildren<LevelLabel>()) ll.gameObject.SetActive(false);
        }
    }

    private void Sparks(int count)
    {
        BloodFX.Burst(transform.position + Vector3.up * 1.2f, new Color(1f, 0.72f, 0.28f), count, 2.6f);
    }

    /// <summary>Смерть: падение на бок с искрами и погружение в землю.</summary>
    private void AnimateDeath()
    {
        _deathT += Time.deltaTime;
        float t = Mathf.Clamp01(_deathT / 0.55f);
        transform.rotation = Quaternion.Euler(0f, _yaw, 90f * t);

        if (_deathT > 0.6f) transform.position -= Vector3.up * 0.3f * Time.deltaTime;

        // дуговые разряды в первые полторы секунды после падения
        _sparkTimer -= Time.deltaTime;
        if (_deathT < 1.8f && _sparkTimer <= 0f)
        {
            _sparkTimer = Random.Range(0.25f, 0.5f);
            Sparks(Random.Range(5, 12));
        }

        if (_deathT > 4f) Destroy(gameObject);
    }

    /// <summary>Тихое удаление без лута и уровня (уборка дальних объектов).</summary>
    public void SilentRemove()
    {
        if (_state == State.Dead) return;
        _state = State.Dead;
        IsDead = true;
        Destroy(gameObject);
    }

    private static float DistanceFlat(Vector3 a, Vector3 b) =>
        new Vector2(a.x - b.x, a.z - b.z).magnitude;
}
