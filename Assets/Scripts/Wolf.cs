using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Волк: процедурная модель из примитивов + простой ИИ:
/// бродячий → погоня за игроком (в радиусе 16 м) → укус → смерть от меча.
/// Труп падает на бок, тонет в земле и исчезает. Счётчик убийств — статик KillCount.
/// </summary>
public class Wolf : MonoBehaviour
{
    public static int KillCount;

    /// <summary>Все волки сессии (B-19: сводка по страху перед огнём без FindObjectsOfType).</summary>
    public static IReadOnlyList<Wolf> All => _all;

    /// <summary>B-19: сколько раз волки были остановлены огнём (диагностика).</summary>
    public static int FireRepels;
    private static float _lastFireLog;

    // B-70: кулдауны звуков (чтобы не спамить при множественных действиях)
    private static float _lastGrowlSound = -999f;
    private static float _lastYelpSound = -999f;

    private enum State { Wander, Chase, Dead }

    private static readonly List<Wolf> _all = new List<Wolf>();
    private static readonly Dictionary<Color, Material> _materials = new Dictionary<Color, Material>();

    private static readonly Color[] Furs =
    {
        new Color(0.46f, 0.45f, 0.47f),   // серый
        new Color(0.27f, 0.26f, 0.28f),   // тёмно-серый
        new Color(0.43f, 0.33f, 0.23f),   // коричневый
        new Color(0.80f, 0.78f, 0.74f),   // белый (редкий)
    };
    private static readonly Color NoseColor = new Color(0.08f, 0.08f, 0.09f);

    private State _state = State.Wander;

    // B-43: волк охотится на дичь (WildBeast) — цель погони, если волк в Wander и зверь в 25 м
    private WildBeast _beastTarget;
    private float _beastChaseTimer;
    private WorldGenerator _world;
    private Transform _player;
    private SwordCombat _playerCombat;

    // B-21: стая теряет интерес к лежащему/мёртвому герою; после подъёма фора 12 с (как у бандитов и роботов)
    private static bool _wasDowned;
    private static float _graceUntil;

    private float _health = 80f;
    private float _nextBleedT = -1f;  // B-75: время следующего «капания крови» (-1 — не капает/сброс)
    private static int _bleedIdSeq;   // B-75: счётчик детерминированных ID (GetInstanceID устарел в Unity 6)
    private int _bleedId;             // B-75: уникальный ID волка (фаза/интервал кровотечения, ключ бюджета)

    /// <summary>B-75: уникальный ID этого волка — ключ бюджета кровотечения; для самопроверок.</summary>
    public int BleedId => _bleedId;
    private float _biteCooldown;
    private float _wanderTimer;
    private Vector3 _wanderTarget;
    private float _legPhase;
    private float _yaw;
    private float _deathT = -1f;
    private CorpseLoot _corpse;   // B-17: труп с лутом (шкура и счёт kills остаются как раньше)
    private float _stagger;
    private float _howlTimer;
    private static float _forcedHealthScale = 1f;
    private static float _forcedDamageScale = 1f;
    private float _zoneDamageMul = 1f;
    public static void ForceNextHealthScale(float s) { _forcedHealthScale = Mathf.Clamp(s, 0.5f, 3f); }
    public static void ForceNextDamageScale(float s) { _forcedDamageScale = Mathf.Clamp(s, 0.5f, 3f); }

    // B-13: стая — вожак воет и созывает стаю в 40 м, раненые отбегают
    private Wolf _packLeader;
    private readonly List<Wolf> _pack = new List<Wolf>();
    private bool _isPackLeader;
    private float _fleeTimer;
    private Vector3 _fleeTarget;

    // B-74: паника стаи — если вожак убит от руки игрока, стая на 8 с убегает от героя
    private float _panicUntil; // Time.time, до которого волк в панике

    // B-19: страх перед огнём — ближайший костёр/факел и удержание у границы круга огня
    private Vector3 _firePos;
    private float _fireDist = float.MaxValue;
    private bool _heldByFire;

    /// <summary>B-19: расстояние до ближайшего огня (для самопроверки).</summary>
    public float FireDistance => _fireDist;
    public bool HeldByFire => _heldByFire;

    private readonly Transform[] _hipPivots = new Transform[4];   // FL, FR, RL, RR
    // M42: шарнирный риг волка — колени, корпус, голова, челюсть, хвост
    private readonly Transform[] _kneePivots = new Transform[4];
    private Transform _bodyPivot, _headPivot, _jawPivot, _tailPivot;
    private float _biteT = -1f;
    private float _animTime, _idleSeed;

    public bool IsDead => _state == State.Dead;
    public float Health => _health;

    /// <summary>B-21: преследует ли волк игрока (для самопроверки -kotest).</summary>
    public bool IsChasingPlayer => _state == State.Chase;

    /// <summary>B-13: является ли волк вожаком стаи.</summary>
    public bool IsPackLeader => _isPackLeader;

    /// <summary>B-74: волк в панике (вожак убит — стая убегает от героя, агро сброшено).</summary>
    public bool IsPanicked => Time.time < _panicUntil;

    /// <summary>Детерминированный индекс спавна (D-04: сохранение состояния мира).</summary>
    public int SpawnIndex { get; private set; }
    private Vector3 _spawnPos;
    /// <summary>Позиция спавна — стабильный ключ KillRegistry (аудит B-1).</summary>
    public Vector3 SpawnPos => _spawnPos;

    private void Awake()
    {
        SpawnIndex = KillRegistry.NextIndex("wolf");
        _bleedId = ++_bleedIdSeq; // B-75: детерминированный ID (замена устаревшему GetInstanceID)
        _spawnPos = transform.position; // аудит B-1
        _health = 80f * _forcedHealthScale;
        _zoneDamageMul = _forcedDamageScale;
        _forcedHealthScale = 1f;
        _forcedDamageScale = 1f;
        _all.Add(this);
        _yaw = Random.Range(0f, 360f);
        _howlTimer = Random.Range(3f, 20f);
        Build();

        // B-13: стая — связать ближайших волков (2-4 особи, радиус 25 м)
        JoinPack();

        // Полоска здоровья над головой
        var hbGo = new GameObject("HealthBar");
        hbGo.transform.SetParent(transform, false);
        hbGo.transform.localPosition = new Vector3(0f, 1.45f, 0f);
        var wolfBar = hbGo.AddComponent<HealthBar>();
        wolfBar.Init(80f, () => Health);
        wolfBar.SetRelation(UnitRelation.Enemy);   // M46: волки — враги (красные)
    }

    /// <summary>Тихое удаление без лута/счёта (KillRegistry после загрузки сохранения, D-04).</summary>
    public void SilentRemove()
    {
        if (_state == State.Dead) return;
        _state = State.Dead;
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        _all.Remove(this);
    }

    private static Material Mat(Color c)
    {
        Material m;
        if (!_materials.TryGetValue(c, out m))
        {
            m = GameShaders.CreateFurMaterial(c);
            _materials[c] = m;
        }
        return m;
    }

    private GameObject Part(string name, Vector3 pos, Vector3 scale, PrimitiveType type, Color color, Quaternion rot = default, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        var mf = go.GetComponent<MeshFilter>();
        GameShaders.EnsureWhiteVertexColors(mf.sharedMesh);
        go.GetComponent<MeshRenderer>().sharedMaterial = Mat(color);
        go.transform.SetParent(parent != null ? parent : transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localRotation = rot;
        return go;
    }

    private GameObject PartMesh(string name, Vector3 pos, Quaternion rot, Mesh mesh, Color color, Transform parent = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent != null ? parent : transform, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = Mat(color);
        return go;
    }

    private GameObject Empty(string name, Vector3 pos, Transform parent = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent != null ? parent : transform, false);
        go.transform.localPosition = pos;
        return go;
    }

    /// <summary>Собирает тело волка. Корень стоит на земле, волк смотрит по +Z.</summary>
    private void Build()
    {
        Color fur = Random.value < 0.08f ? Furs[3] : Furs[Random.Range(0, 3)];
        Color belly = Color.Lerp(fur, new Color(0.80f, 0.76f, 0.68f), 0.4f);
        _idleSeed = SpawnIndex * 1.61f;

        // M42: туловище на пивоте — покачивание при беге, наклон в погоне и укусе
        _bodyPivot = Empty("BodyPivot", new Vector3(0f, 0.52f, 0.02f)).transform;

        // Туловище: капсула вдоль Z, грудь, брюхо и круп — объёмный силуэт вместо одного цилиндра
        Part("Body", Vector3.zero, new Vector3(0.32f, 0.46f, 0.34f),
             PrimitiveType.Capsule, fur, Quaternion.Euler(90f, 0f, 0f), _bodyPivot);
        Part("Chest", new Vector3(0f, 0.02f, 0.24f), new Vector3(0.34f, 0.40f, 0.28f),
             PrimitiveType.Sphere, fur, Quaternion.identity, _bodyPivot);
        Part("Belly", new Vector3(0f, -0.10f, 0.02f), new Vector3(0.26f, 0.20f, 0.62f),
             PrimitiveType.Sphere, belly, Quaternion.identity, _bodyPivot);
        Part("Rump", new Vector3(0f, 0.01f, -0.30f), new Vector3(0.31f, 0.34f, 0.26f),
             PrimitiveType.Sphere, fur, Quaternion.identity, _bodyPivot);

        // Голова на пивоте у шеи: кивок при беге, оглядывание, выпад при укусе
        _headPivot = Empty("HeadPivot", new Vector3(0f, 0.15f, 0.40f), _bodyPivot).transform;
        Part("Head", new Vector3(0f, 0f, 0.07f), new Vector3(0.22f, 0.20f, 0.24f), PrimitiveType.Cube, fur, Quaternion.identity, _headPivot);
        Part("Brow", new Vector3(0f, 0.07f, 0.12f), new Vector3(0.23f, 0.05f, 0.14f), PrimitiveType.Cube,
             Color.Lerp(fur, Color.black, 0.25f), Quaternion.identity, _headPivot);
        Part("Snout", new Vector3(0f, -0.055f, 0.23f), new Vector3(0.12f, 0.10f, 0.20f), PrimitiveType.Cube, fur, Quaternion.identity, _headPivot);
        Part("Nose", new Vector3(0f, -0.05f, 0.345f), new Vector3(0.06f, 0.055f, 0.05f), PrimitiveType.Cube, NoseColor, Quaternion.identity, _headPivot);
        Part("EyeL", new Vector3(0.095f, 0.035f, 0.175f), new Vector3(0.025f, 0.03f, 0.035f), PrimitiveType.Cube, NoseColor, Quaternion.identity, _headPivot);
        Part("EyeR", new Vector3(-0.095f, 0.035f, 0.175f), new Vector3(0.025f, 0.03f, 0.035f), PrimitiveType.Cube, NoseColor, Quaternion.identity, _headPivot);

        // Нижняя челюсть на пивоте — раскрывается в рычании и укусе
        _jawPivot = Empty("JawPivot", new Vector3(0f, -0.10f, 0.14f), _headPivot).transform;
        Part("Jaw", new Vector3(0f, -0.02f, 0.10f), new Vector3(0.11f, 0.045f, 0.19f), PrimitiveType.Cube,
             Color.Lerp(fur, belly, 0.5f), Quaternion.identity, _jawPivot);
        Part("FangL", new Vector3(0.04f, 0.02f, 0.19f), new Vector3(0.018f, 0.05f, 0.018f), PrimitiveType.Cube, Color.white, Quaternion.identity, _jawPivot);
        Part("FangR", new Vector3(-0.04f, 0.02f, 0.19f), new Vector3(0.018f, 0.05f, 0.018f), PrimitiveType.Cube, Color.white, Quaternion.identity, _jawPivot);

        // Уши — на голове, торчком
        var earMesh = ProceduralMesh.TaperedCylinder(6, 0.05f, 0.008f, 0.14f, 1);
        PartMesh("EarL", new Vector3(0.075f, 0.085f, -0.02f), Quaternion.Euler(0f, 0f, -8f), earMesh, fur, _headPivot);
        PartMesh("EarR", new Vector3(-0.075f, 0.085f, -0.02f), Quaternion.Euler(0f, 0f, 8f), earMesh, fur, _headPivot);

        // Хвост на пивоте у крупа: виляет в покое, вытягивается на бегу
        _tailPivot = Empty("TailPivot", new Vector3(0f, 0.03f, -0.38f), _bodyPivot).transform;
        var tailMesh = ProceduralMesh.TaperedCylinder(6, 0.065f, 0.02f, 0.42f, 1);
        PartMesh("Tail", Vector3.zero, Quaternion.Euler(-128f, 0f, 0f), tailMesh, fur, _tailPivot);

        // Лапы: 4 двухзвенные лапы (бедро → колено → ступня) — походка с подгибом колена
        var legPos = new Vector3[]
        {
            new Vector3( 0.12f, 0f,  0.28f),   // передняя левая
            new Vector3(-0.12f, 0f,  0.28f),   // передняя правая
            new Vector3( 0.12f, 0f, -0.34f),   // задняя левая
            new Vector3(-0.12f, 0f, -0.34f),   // задняя правая
        };
        for (int i = 0; i < 4; i++)
        {
            var pivot = Empty("HipPivot" + i, legPos[i], _bodyPivot).transform;
            _hipPivots[i] = pivot;

            Part("Leg" + i, new Vector3(0f, -0.12f, 0f), new Vector3(0.12f, 0.12f, 0.12f), PrimitiveType.Capsule, fur, Quaternion.identity, pivot);
            var knee = Empty("KneePivot" + i, new Vector3(0f, -0.24f, 0f), pivot).transform;
            _kneePivots[i] = knee;
            Part("Shin" + i, new Vector3(0f, -0.11f, 0f), new Vector3(0.10f, 0.11f, 0.10f), PrimitiveType.Capsule, fur, Quaternion.identity, knee);
            Part("Paw" + i, new Vector3(0f, -0.245f, 0.04f), new Vector3(0.10f, 0.05f, 0.15f), PrimitiveType.Cube, NoseColor, Quaternion.identity, knee);
        }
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

        _biteCooldown -= Time.deltaTime;
        float dt = Time.deltaTime;

        float distToPlayer = _player != null ? DistanceFlat(transform.position, _player.position) : 999f;

        Vector3 moveDir = Vector3.zero;
        float speed = 0f;

        // B-13: ночь — агрессивнее (радиус обнаружения ×1.5)
        // M24 (Agent A): из скрытности героя замечают позже (доля от радиуса, вблизи — всегда)
        // B-50: пыльная буря снижает обнаружение (×0.6)
        float detectRadius = Stealth.DetectRange((IsNightAggression() ? 24f : 16f) * DayNightCycle.StormMul, transform);
        // B-21: лежащего/мёртвого героя стая не преследует; после подъёма 12 с фора
        bool heroOut = Knockout.IsDowned || ControlsHint.IsGameOver;
        if (heroOut) _wasDowned = true;
        else if (_wasDowned)
        {
            _wasDowned = false;
            _graceUntil = Time.time + 12f;
            Debug.Log("[AI] интерес к герою потерян (волки)");
        }
        if (!heroOut && Time.time >= _graceUntil && _state == State.Wander && distToPlayer < detectRadius)
            _state = State.Chase;
        else if (_state == State.Chase && (heroOut || distToPlayer > detectRadius + 8f))
            _state = State.Wander;

        // B-43: волк в Wander замечает дичь (WildBeast) в 25 м и переходит в погоню
        if (_state == State.Wander && _beastTarget == null)
        {
            _beastTarget = FindNearestBeast(transform.position, 25f);
            if (_beastTarget != null) _beastChaseTimer = 0f;
        }
        if (_beastTarget != null)
        {
            _beastChaseTimer += dt;
            // Погоня за дичью: идти к зверю, пока он жив и не дальше 45 м
            if (_beastTarget == null || _beastTarget.IsDead || _beastChaseTimer > 10f)
            {
                _beastTarget = null; // цель потеряна
            }
            else
            {
                float distToBeast = DistanceFlat(transform.position, _beastTarget.transform.position);
                if (distToBeast > 45f)
                {
                    _beastTarget = null; // дичь ушла — брошено
                }
                else if (distToBeast <= 1.5f && _biteCooldown <= 0f)
                {
                    // Укус дичи: урон 6 (как у волка по игроку)
                    _biteCooldown = 1.1f;
                    int damage = 6;
                    _beastTarget.TakeDamage(damage);
                    Debug.Log($"[Wolf] волк укусил зверя: урон {damage}, HP зверя={_beastTarget.Health}");

                    // Если герой рядом (≤ 20 м) — лог «стая загнала зверя»
                    if (distToPlayer <= 20f)
                        Debug.Log("[Wolf] стая загнала зверя");
                }
            }
        }

        // Переключение на героя, если он в 14–16 м или нанёс урон (обычная логика выше)

        // B-13: вожак воет раз в 7-22 с, если рядом игрок (< 80 м)
        _howlTimer -= dt;
        if (_howlTimer <= 0f)
        {
            _howlTimer = Random.Range(7f, 22f);
            if (distToPlayer < 80f && !IsPanicked) // B-74: в панике не воют
            {
                if (_isPackLeader && _pack.Count >= 2)
                    Howl(); // вожак созывает стаю
                else
                    GameAudio.PlayAt(transform.position, GameAudio.Howl, 0.8f, Random.Range(0.85f, 1.2f)); // одиночный вой
            }
        }

        // B-75: кровотечение тяжелораненого — HP ≤ 25% (максимум волка 80), герой в 30 м,
        // раз в 1.0–1.5 с маленькая капля крови (интервал/фаза детерминированы по _bleedId).
        // Точка ниже, чем у бандита. После смерти и при HP > 25% не капает; бюджет ≤ 8 (BloodFX.TryBleed).
        if (!IsDead && _health > 0f && _health <= 0.25f * 80f && distToPlayer <= 30f)
        {
            if (_nextBleedT < 0f) _nextBleedT = Time.time + (_bleedId % 10) * 0.1f;
            if (Time.time >= _nextBleedT)
            {
                _nextBleedT = Time.time + (1.0f + 0.1f * (_bleedId % 6)); // интервал 1.0–1.5 с
                if (BloodFX.TryBleed(_bleedId, transform.position, _player != null ? _player.position : transform.position))
                    BloodFX.Burst(transform.position + Vector3.up * 0.5f, new Color(0.5f, 0.08f, 0.06f), 2, 0.6f);
            }
        }
        else
        {
            _nextBleedT = -1f; // сброс: не ранен / мёртв / герой далеко
        }

        // B-13: раненый волк отбегает
        if (_fleeTimer > 0f)
        {
            _fleeTimer -= dt;
            Vector3 toFlee = _fleeTarget - transform.position;
            toFlee.y = 0f;
            if (toFlee.magnitude > 1f)
            {
                moveDir = toFlee.normalized;
                speed = 3.5f; // бегёт быстрее
            }
        }

        // B-74: паника — вожак убит, стая убегает от героя (скорость побега, не кусает, не воет,
        // агро сброшено). Паника — приоритетная ветка движения: перекрывает блуждание/погоню.
        if (IsPanicked)
        {
            _state = State.Wander; // агро сброшено — волк не преследует
            _beastTarget = null;   // не гонится за дичью в панике
            if (_player != null)
            {
                Vector3 away = transform.position - _player.position;
                away.y = 0f;
                if (away.sqrMagnitude > 0.001f)
                {
                    moveDir = away.normalized;
                    speed = 3.5f; // бежит со скоростью побега
                }
            }
        }
        else if (_state == State.Wander && _fleeTimer <= 0f)
        {
            // B-43: если есть цель-зверь — идти к нему, иначе блуждать
            if (_beastTarget != null && !_beastTarget.IsDead)
            {
                Vector3 toBeast = _beastTarget.transform.position - transform.position;
                toBeast.y = 0f;
                if (toBeast.magnitude > 1.4f)
                {
                    moveDir = toBeast.normalized;
                    speed = 3.9f; // скорость погони за дичью
                }
            }
            else
            {
                _wanderTimer -= dt;
                if (_wanderTimer <= 0f)
                {
                    _wanderTimer = Random.Range(1.5f, 4.5f);
                    _wanderTarget = transform.position + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f));
                }
                Vector3 to = _wanderTarget - transform.position;
                to.y = 0f;
                if (to.magnitude > 0.7f)
                {
                    moveDir = to.normalized;
                    speed = 1.3f;
                }
            }
        }
        else // Chase
        {
            if (_player != null)
            {
                Vector3 toP = _player.position - transform.position;
                toP.y = 0f;

                // B-13: ночь — скорость +20%
                float chaseSpeed = IsNightAggression() ? 4.7f : 3.9f;

                // B-13: окружение с флангов — целевой угол вокруг игрока (180°)
                Vector3 targetPos;
                if (_pack.Count >= 2 && distToPlayer < 20f)
                {
                    // Стая окружает: каждый волк занимает свой сектор
                    int myIndex = _pack.IndexOf(this);
                    if (myIndex < 0) myIndex = 0;
                    float angleOffset = (myIndex - _pack.Count * 0.5f) * (180f / _pack.Count);
                    float currentAngle = Mathf.Atan2(toP.z, toP.x) * Mathf.Rad2Deg;
                    float targetAngle = currentAngle + angleOffset;
                    
                    // Целевая позиция — на окружности вокруг игрока на радиусе ~2 м
                    targetPos = _player.position + new Vector3(
                        Mathf.Cos(targetAngle * Mathf.Deg2Rad) * 2f, 0f,
                        Mathf.Sin(targetAngle * Mathf.Deg2Rad) * 2f);
                }
                else
                {
                    targetPos = _player.position;
                }

                Vector3 toTarget = targetPos - transform.position;
                toTarget.y = 0f;
                if (toTarget.magnitude > 1.45f)
                {
                    moveDir = toTarget.normalized;
                    speed = chaseSpeed;
                }
                else if (_biteCooldown <= 0f)
                {
                    _biteCooldown = 1.1f;
                    Bite();
                    
                    // B-13: раненый волк отбегает после укуса
                    FleeIfWounded();
                }
            }
        }

        // Расталкивание с другими волками (стая не сваливается в кучу)
        Vector3 sep = Vector3.zero;
        foreach (var other in _all)
        {
            if (other == this || other._state == State.Dead) continue;
            Vector3 d = transform.position - other.transform.position;
            d.y = 0f;
            float m = d.magnitude;
            if (m < 0.9f && m > 0.001f) sep += d / m * (0.9f - m);
        }

        // оглушение после удара мечом
        if (_stagger > 0f)
        {
            _stagger -= dt;
            moveDir = Vector3.zero;
            speed = 0f;
        }

        // во время погони волк смотрит на игрока
        float targetYaw = _yaw;
        if (_state == State.Chase && _player != null)
        {
            Vector3 toP = _player.position - transform.position;
            targetYaw = Mathf.Atan2(toP.x, toP.z) * Mathf.Rad2Deg;
        }
        else if (moveDir.sqrMagnitude > 0.0001f)
            targetYaw = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg;

        Vector3 move = moveDir * speed + sep * 2.2f;

        // B-19: страх перед огнём — к горящему факелу или костру ближе Torch.WolfKeepOut волк
        // не подходит. Если огонь стоит на пути, волк обходит его по кругу.
        bool fireNear = Torch.TryGetNearestFire(transform.position, out _firePos, out _fireDist);
        if (fireNear && _fireDist < Torch.WolfKeepOut + 4f)
        {
            Vector3 away = transform.position - _firePos;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f)
            {
                away.Normalize();
                if (speed > 0.05f && Vector3.Dot(moveDir, away) < 0f)
                {
                    // Цель за огнём: вместо лобового хода — по касательной вокруг круга огня
                    Vector3 tangent = Vector3.Cross(Vector3.up, away);
                    if (Vector3.Dot(tangent, moveDir) < 0f) tangent = -tangent;
                    move = tangent * speed + sep * 2.2f;
                }
                float push = Mathf.Clamp01((Torch.WolfKeepOut + 4f - _fireDist) / 4f);
                move += away * (4f * push);
            }
        }

        if (move.sqrMagnitude > 0.0001f)
        {
            move = Vector3.ClampMagnitude(move, 4.5f);
            transform.position += move * dt;
        }

        // Жёсткая граница: волк никогда не заходит в круг огня
        bool held = false;
        if (fireNear)
        {
            Vector3 d = transform.position - _firePos;
            d.y = 0f;
            float m = d.magnitude;
            if (m < Torch.WolfKeepOut)
            {
                transform.position = new Vector3(_firePos.x, transform.position.y, _firePos.z)
                                     + (m < 0.01f ? Vector3.right : d / m) * Torch.WolfKeepOut;
                _fireDist = Torch.WolfKeepOut;
            }
            held = _fireDist < Torch.WolfKeepOut + 4f; // вошёл в зону отпугивания
        }

        // Диагностика: первое удержание волка у огня — в лог (не чаще раза в 5 с)
        if (held)
        {
            if (!_heldByFire)
            {
                _heldByFire = true;
                FireRepels++;
                if (Time.time - _lastFireLog > 5f)
                {
                    _lastFireLog = Time.time;
                    Debug.Log($"[Wolf] огонь держит волка на дистанции {_fireDist:0.0} м; остановлено огнём: {FireRepels}");
                }
            }
        }
        else if (_heldByFire && _fireDist > Torch.WolfKeepOut + 5f) _heldByFire = false;
        _yaw = Mathf.LerpAngle(_yaw, targetYaw, 1f - Mathf.Exp(-8f * dt));

        // Прилипание к рельефу (мир теперь бесконечный, чанкенный)
        float cx = transform.position.x;
        float cz = transform.position.z;
        transform.position = new Vector3(cx, _world.GetHeight(cx, cz), cz);
        transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

        AnimateLegs(speed);
    }

    /// <summary>M42: походка с коленями, покачиванием корпуса, вилянием хвоста, укусом и оглушением.</summary>
    private void AnimateLegs(float speed)
    {
        float dt = Time.deltaTime;
        _animTime += dt;
        float gait = Mathf.Clamp01(speed / 4.2f);
        _legPhase += speed * dt * (3.0f + 0.4f * gait);
        float amp = gait > 0.01f ? Mathf.Lerp(10f, 42f, gait) : 0f;
        float s = Mathf.Sin(_legPhase);
        float c = Mathf.Cos(_legPhase);
        float idle = 1f - gait;

        // M42: укус — голова и корпус бросаются вперёд, челюсть раскрывается и захлопывается
        float biteOpen = 0f, biteLunge = 0f;
        if (_biteT >= 0f)
        {
            _biteT += dt;
            float dur = 0.42f;
            float k = Mathf.Clamp01(_biteT / dur);
            biteOpen = Mathf.Sin(Mathf.Clamp01(k / 0.55f) * Mathf.PI);
            biteLunge = Mathf.Sin(k * Mathf.PI);
            if (_biteT >= dur) _biteT = -1f;
        }

        // Диагональные пары: FL(0)+RR(3) в фазе, FR(1)+RL(2) в противофазе
        float[] sign = { 1f, -1f, -1f, 1f };
        for (int i = 0; i < 4; i++)
        {
            if (_hipPivots[i] != null)
                _hipPivots[i].localRotation = Quaternion.Euler(sign[i] * s * amp, 0f, 0f);
            if (_kneePivots[i] != null)
            {
                // Колено подгибается на маховой фазе (лапа идёт вперёд)
                float swing = Mathf.Max(0f, -sign[i] * c);
                float bend = swing * Mathf.Lerp(26f, 48f, gait) + 4f * gait;
                _kneePivots[i].localRotation = Quaternion.Euler(bend, 0f, 0f);
            }
        }

        // Корпус: покачивание в такт шагу, наклон вперёд на бегу, дыхание в покое, отдача от удара
        float breath = Mathf.Sin(_animTime * 1.8f + _idleSeed) * idle;
        float impact = Mathf.Clamp01(_stagger / 0.25f);
        if (_bodyPivot != null)
        {
            Vector3 bp = _bodyPivot.localPosition;
            bp.y = 0.52f + Mathf.Abs(s) * 0.022f * gait - 0.02f * biteLunge + breath * 0.006f;
            bp.z = 0.02f + 0.05f * biteLunge - impact * 0.05f;
            _bodyPivot.localPosition = bp;
            _bodyPivot.localRotation = Quaternion.Euler(
                4f * gait + Mathf.Abs(s) * 2.5f * gait + 10f * biteLunge - impact * 12f,
                0f, s * 2.4f * gait + impact * 8f);
        }

        // Голова стабилизирует корпус, кивает на бегу, в покое оглядывается; укус — выпад вперёд
        if (_headPivot != null)
            _headPivot.localRotation = Quaternion.Euler(
                -4f * gait - Mathf.Sin(_legPhase * 2f) * 2.5f * gait + 6f * biteLunge - 10f * biteOpen + breath * 1.5f,
                Mathf.Sin(_animTime * 0.45f + _idleSeed) * 10f * idle - impact * 12f,
                0f);

        // Челюсть: приоткрыта в рычании/укусе, чуть приоткрыта в беге
        if (_jawPivot != null)
            _jawPivot.localRotation = Quaternion.Euler(6f * gait + 26f * biteOpen, 0f, 0f);

        // Хвост: виляет в покое, вытягивается и покачивается на бегу
        if (_tailPivot != null)
        {
            float wag = Mathf.Sin(_animTime * (3.2f + 4f * gait) + _idleSeed) * (14f + 10f * gait) * (1f - 0.4f * biteLunge);
            _tailPivot.localRotation = Quaternion.Euler(-10f * gait + 8f * biteLunge + breath * 2f, wag, 0f);
        }
    }

    private void Bite()
    {
        _biteT = 0f;   // M42: анимация выпада и раскрытия челюсти
        // B-70: звук рычания при укусе, кулдаун 0.5 с
        if (Time.time - _lastGrowlSound >= 0.5f)
        {
            _lastGrowlSound = Time.time;
            GameAudio.PlayAt(transform.position + Vector3.up * 0.6f, GameAudio.WolfGrowl, 0.5f, Random.Range(0.9f, 1.1f));
        }
        
        if (_playerCombat == null && _player != null)
            _playerCombat = _player.GetComponent<SwordCombat>();
        if (_playerCombat != null)
        {
            // B-13: ночь — урон +15%
            float damage = (IsNightAggression() ? 13.8f : 12f) * _zoneDamageMul;
            _playerCombat.TakeDamage(damage, gameObject);
        }
    }

    /// <summary>Урон: отбрасывание от атакующего, оглушение, брызги; смерть -> счётчик.</summary>
    public void TakeDamage(float amount, Vector3 fromPos = default)
    {
        if (_state == State.Dead) return;
        _health -= amount;

        // B-70: звук воя при получении урона, кулдаун 0.5 с
        if (Time.time - _lastYelpSound >= 0.5f)
        {
            _lastYelpSound = Time.time;
            GameAudio.PlayAt(transform.position + Vector3.up * 0.7f, GameAudio.WolfYelp, 0.55f, Random.Range(0.95f, 1.1f));
        }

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
        BloodFX.BurstDirectional(transform.position + Vector3.up * 0.7f, bdir, new Color(0.5f, 0.08f, 0.06f), 8);

        if (_health <= 0f)
        {
            GameAudio.PlayAt(transform.position + Vector3.up * 0.7f, GameAudio.WolfYelp, 0.5f, 0.85f); // B-70: звук смерти волка
            _state = State.Dead;
            KillCount++;
            GameProgress.OnWolfKilled(IsPackLeader); // M30: 20 опыта (вожак стаи — 30); уведомление о уровне — в GameProgress
            KillRegistry.Record("wolf", _spawnPos, 1);
            QuestSystem.Instance.NotifyEnemyKilled(1, "wolf");
            GameAudio.PlayAt(transform.position, GameAudio.Thud, 0.8f, 1f);
            if (Random.value < 0.7f)
                Inventory.Add("шкура волка");
            _deathT = 0f;
            BloodFX.Burst(transform.position + Vector3.up * 0.6f, new Color(0.45f, 0.07f, 0.05f), 16, 3f);
            BloodFX.Pool(transform.position, 0.8f); // M38: лужа крови на земле
            _corpse = CorpseLoot.Attach(gameObject, CorpseLoot.Kind.Wolf); // B-17: с волка — сушёное мясо

            // B-74: гибель вожака обращает его стаю в панику на 8 с
            if (_isPackLeader) PackPanic(transform.position);
        }
    }

    /// <summary>
    /// B-74: паника стаи — гибель вожака от руки игрока. Все живые участники его стаи
    /// (_pack, не мёртвые, в 30 м от погибшего, кроме самого погибшего) на 8 секунд убегают
    /// от героя (скорость побега, не кусают, не воют, агро сброшено); после паники возвращаются
    /// к обычному поведению. Лог [Wolf] вожак пал — стая бежит (N волков).
    /// </summary>
    private void PackPanic(Vector3 leaderPos)
    {
        int panicked = 0;
        foreach (var member in _pack)
        {
            if (member == null || member == this || member.IsDead) continue;
            if (DistanceFlat(member.transform.position, leaderPos) > 30f) continue;
            member._panicUntil = Time.time + 8f;
            panicked++;
        }
        if (panicked > 0)
            Debug.Log($"[Wolf] вожак пал — стая бежит ({panicked} волков)");
    }

    /// <summary>Смерть: падение на бок; труп с лутом лежит минуту (B-17), затем тонет в земле и исчезает.</summary>
    private void AnimateDeath()
    {
        _deathT += Time.deltaTime;
        float t = Mathf.Clamp01(_deathT / 0.5f);
        transform.rotation = Quaternion.Euler(0f, _yaw, 90f * t);

        // B-17: обыскиваемое тело лежит дольше; без него — прежние 3 секунды
        float rest = _corpse != null ? CorpseLoot.Lifetime : 0.6f;
        if (_deathT > rest)
            transform.position -= Vector3.up * 0.35f * Time.deltaTime;

        if (_deathT > rest + 2.4f)
            Destroy(gameObject);
    }

    private static float DistanceFlat(Vector3 a, Vector3 b)
    {
        return new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }

    /// <summary>B-13: присоединиться к стае или создать новую (2-4 особи, радиус 25 м).</summary>
    private void JoinPack()
    {
        // Ищем ближайшую стаю (лидера в 25 м)
        Wolf nearestLeader = null;
        float nearestDist = 25f;

        foreach (var other in _all)
        {
            if (other == this || other.IsDead || !other._isPackLeader) continue;
            float d = DistanceFlat(transform.position, other.transform.position);
            if (d < nearestDist) { nearestDist = d; nearestLeader = other; }
        }

        if (nearestLeader != null && nearestLeader._pack.Count < 4)
        {
            // Присоединяемся к существующей стае
            _packLeader = nearestLeader;
            nearestLeader._pack.Add(this);
            _pack.Add(this);
        }
        else
        {
            // Создаём свою стаю: ищем 1-3 ближайших волков в 25 м
            _isPackLeader = true;
            _pack.Add(this);

            var nearbyWolves = new List<Wolf>();
            foreach (var other in _all)
            {
                if (other == this || other.IsDead || other._isPackLeader) continue;
                float d = DistanceFlat(transform.position, other.transform.position);
                if (d < 25f) nearbyWolves.Add(other);
            }

            // Случайный размер стаи 2-4 (включая себя)
            int packSize = Random.Range(1, 4); // 1..3 дополнительных волка
            for (int i = 0; i < Mathf.Min(packSize, nearbyWolves.Count); i++)
            {
                var member = nearbyWolves[i];
                member._packLeader = this;
                member._pack.Add(this);
                _pack.Add(member);
            }

            if (_pack.Count >= 2)
                Debug.Log($"[Wolf] pack created: {_pack.Count} wolves");
        }
    }

    /// <summary>B-13: вой вожака — созывает стаю в 40 м.</summary>
    private void Howl()
    {
        if (!_isPackLeader || _pack.Count < 2) return;

        GameAudio.PlayAt(transform.position, GameAudio.Howl, 1.0f, 0.8f);
        Debug.Log($"[Wolf] howl assembled: {_pack.Count} wolves");

        // Все члены стаи бегут к вожаку
        Vector3 leaderPos = transform.position;
        foreach (var member in _pack)
        {
            if (member == this || member.IsDead) continue;
            member._wanderTarget = leaderPos;
            member._state = State.Chase;
        }
    }

    /// <summary>B-13: раненый волк (HP < 25%) отбегает на 12-15 м и возвращается со стаей.</summary>
    private void FleeIfWounded()
    {
        if (_health >= _health * 0.25f) return; // не ранен

        _fleeTimer = 3f;
        // Отбегаем от игрока на 12-15 м
        if (_player != null)
        {
            Vector3 away = transform.position - _player.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.001f)
            {
                _fleeTarget = transform.position + away.normalized * Random.Range(12f, 15f);
            }
        }
    }

    /// <summary>B-13: проверить, не ночь ли (агрессивнее ночью).</summary>
    private bool IsNightAggression()
    {
        return DayNightCycle.IsNight;
    }

    /// <summary>B-43: найти ближайшего зверя (WildBeast) в радиусе.</summary>
    private WildBeast FindNearestBeast(Vector3 from, float radius)
    {
        WildBeast nearest = null;
        float best = radius;
        foreach (var b in FindObjectsOfType<WildBeast>())
        {
            if (b == null || b.IsDead) continue;
            float d = DistanceFlat(transform.position, b.transform.position);
            if (d < best) { best = d; nearest = b; }
        }
        return nearest;
    }
}