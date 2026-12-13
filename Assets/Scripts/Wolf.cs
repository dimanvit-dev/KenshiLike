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
    private WorldGenerator _world;
    private Transform _player;
    private SwordCombat _playerCombat;

    private float _health = 80f;
    private float _biteCooldown;
    private float _wanderTimer;
    private Vector3 _wanderTarget;
    private float _legPhase;
    private float _yaw;
    private float _deathT = -1f;
    private float _stagger;
    private float _howlTimer;

    private readonly Transform[] _hipPivots = new Transform[4];   // FL, FR, RL, RR

    public bool IsDead => _state == State.Dead;
    public float Health => _health;

    /// <summary>Детерминированный индекс спавна (D-04: сохранение состояния мира).</summary>
    public int SpawnIndex { get; private set; }
    private Vector3 _spawnPos;
    /// <summary>Позиция спавна — стабильный ключ KillRegistry (аудит B-1).</summary>
    public Vector3 SpawnPos => _spawnPos;

    private void Awake()
    {
        SpawnIndex = KillRegistry.NextIndex("wolf");
        _spawnPos = transform.position; // аудит B-1
        _all.Add(this);
        _yaw = Random.Range(0f, 360f);
        _howlTimer = Random.Range(3f, 20f);
        Build();

        // Полоска здоровья над головой
        var hbGo = new GameObject("HealthBar");
        hbGo.transform.SetParent(transform, false);
        hbGo.transform.localPosition = new Vector3(0f, 1.45f, 0f);
        hbGo.AddComponent<HealthBar>().Init(80f, () => Health);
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

    private GameObject Part(string name, Vector3 pos, Vector3 scale, PrimitiveType type, Color color, Quaternion rot = default)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        var mf = go.GetComponent<MeshFilter>();
        GameShaders.EnsureWhiteVertexColors(mf.sharedMesh);
        go.GetComponent<MeshRenderer>().sharedMaterial = Mat(color);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localRotation = rot;
        return go;
    }

    private GameObject PartMesh(string name, Vector3 pos, Quaternion rot, Mesh mesh, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = Mat(color);
        return go;
    }

    private GameObject Empty(string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = pos;
        return go;
    }

    /// <summary>Собирает тело волка. Корень стоит на земле, волк смотрит по +Z.</summary>
    private void Build()
    {
        Color fur = Random.value < 0.08f ? Furs[3] : Furs[Random.Range(0, 3)];

        // Туловище: капсула, лёжа вдоль Z
        Part("Body", new Vector3(0f, 0.52f, 0.02f), new Vector3(0.32f, 0.46f, 0.34f),
             PrimitiveType.Capsule, fur, Quaternion.Euler(90f, 0f, 0f));

        // Голова + морда + нос
        Part("Head", new Vector3(0f, 0.68f, 0.50f), new Vector3(0.21f, 0.20f, 0.24f), PrimitiveType.Cube, fur);
        Part("Snout", new Vector3(0f, 0.61f, 0.66f), new Vector3(0.12f, 0.11f, 0.20f), PrimitiveType.Cube, fur);
        Part("Nose", new Vector3(0f, 0.61f, 0.77f), new Vector3(0.055f, 0.055f, 0.05f), PrimitiveType.Cube, NoseColor);

        // Уши
        var earMesh = ProceduralMesh.TaperedCylinder(6, 0.05f, 0.008f, 0.12f, 1);
        PartMesh("EarL", new Vector3(0.075f, 0.82f, 0.46f), Quaternion.identity, earMesh, fur);
        PartMesh("EarR", new Vector3(-0.075f, 0.82f, 0.46f), Quaternion.identity, earMesh, fur);

        // Хвост: сужающийся цилиндр, назад-вниз
        var tailMesh = ProceduralMesh.TaperedCylinder(6, 0.06f, 0.02f, 0.40f, 1);
        PartMesh("Tail", new Vector3(0f, 0.56f, -0.42f), Quaternion.Euler(-120f, 0f, 0f), tailMesh, fur);

        // Лапы: 4 пиота с капсульными сегментами и ступнями
        var legPos = new Vector3[]
        {
            new Vector3( 0.12f, 0.50f,  0.30f),   // передняя левая
            new Vector3(-0.12f, 0.50f,  0.30f),   // передняя правая
            new Vector3( 0.12f, 0.50f, -0.32f),   // задняя левая
            new Vector3(-0.12f, 0.50f, -0.32f),   // задняя правая
        };
        for (int i = 0; i < 4; i++)
        {
            var pivot = Empty("HipPivot" + i, legPos[i]).transform;
            _hipPivots[i] = pivot;

            var leg = Part("Leg" + i, Vector3.zero, new Vector3(0.11f, 0.26f, 0.11f), PrimitiveType.Capsule, fur);
            leg.transform.SetParent(pivot, false);
            leg.transform.localPosition = new Vector3(0f, -0.26f, 0f);

            var paw = Part("Paw" + i, Vector3.zero, new Vector3(0.09f, 0.05f, 0.13f), PrimitiveType.Cube, NoseColor);
            paw.transform.SetParent(pivot, false);
            paw.transform.localPosition = new Vector3(0f, -0.50f, 0.03f);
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

        if (_state == State.Wander && distToPlayer < 16f)
            _state = State.Chase;
        else if (_state == State.Chase && distToPlayer > 24f)
            _state = State.Wander;

        // случайный вой волков рядом с игроком
        _howlTimer -= dt;
        if (_howlTimer <= 0f)
        {
            _howlTimer = Random.Range(7f, 22f);
            if (distToPlayer < 80f)
                GameAudio.PlayAt(transform.position, GameAudio.Howl, 0.8f, Random.Range(0.85f, 1.2f));
        }

        Vector3 moveDir = Vector3.zero;
        float speed = 0f;

        if (_state == State.Wander)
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
        else // Chase
        {
            if (_player != null)
            {
                Vector3 toP = _player.position - transform.position;
                toP.y = 0f;
                if (toP.magnitude > 1.45f)
                {
                    moveDir = toP.normalized;
                    speed = 3.9f;   // чуть быстрее ходьбы игрока — уйти беггом можно
                }
                else if (_biteCooldown <= 0f)
                {
                    _biteCooldown = 1.1f;
                    Bite();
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
        if (move.sqrMagnitude > 0.0001f)
        {
            move = Vector3.ClampMagnitude(move, 4.5f);
            transform.position += move * dt;
        }
        _yaw = Mathf.LerpAngle(_yaw, targetYaw, 1f - Mathf.Exp(-8f * dt));

        // Прилипание к рельефу (мир теперь бесконечный, чанкенный)
        float cx = transform.position.x;
        float cz = transform.position.z;
        transform.position = new Vector3(cx, _world.GetHeight(cx, cz), cz);
        transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

        AnimateLegs(speed);
    }

    /// <summary>Цепная походка: диагональные пары лап в противофазе.</summary>
    private void AnimateLegs(float speed)
    {
        _legPhase += speed * Time.deltaTime * 3.0f;
        float amp = speed > 0.05f ? Mathf.Clamp(speed * 7f, 8f, 34f) : 0f;
        float s = Mathf.Sin(_legPhase);

        if (_hipPivots[0] != null) _hipPivots[0].localRotation = Quaternion.Euler(s * amp, 0f, 0f);
        if (_hipPivots[1] != null) _hipPivots[1].localRotation = Quaternion.Euler(-s * amp, 0f, 0f);
        if (_hipPivots[2] != null) _hipPivots[2].localRotation = Quaternion.Euler(-s * amp, 0f, 0f);
        if (_hipPivots[3] != null) _hipPivots[3].localRotation = Quaternion.Euler(s * amp, 0f, 0f);
    }

    private void Bite()
    {
        if (_playerCombat == null && _player != null)
            _playerCombat = _player.GetComponent<SwordCombat>();
        if (_playerCombat != null)
            _playerCombat.TakeDamage(12f, gameObject);
    }

    /// <summary>Урон: отбрасывание от атакующего, оглушение, брызги; смерть -> счётчик.</summary>
    public void TakeDamage(float amount, Vector3 fromPos = default)
    {
        if (_state == State.Dead) return;
        _health -= amount;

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
            _state = State.Dead;
            KillCount++;
            int levelBefore = GameProgress.PlayerLevel;
            GameProgress.OnWolfKilled();
            if (GameProgress.PlayerLevel > levelBefore)
                ControlsHint.Notice($"Уровень {GameProgress.PlayerLevel}! Волков до следующего: {GameProgress.WolvesLeft}");
            KillRegistry.Record("wolf", _spawnPos, 1);
            QuestSystem.Instance.NotifyEnemyKilled(1, "wolf");
            GameAudio.PlayAt(transform.position, GameAudio.Thud, 0.8f, 1f);
            if (Random.value < 0.7f)
                Inventory.Add("шкура волка");
            _deathT = 0f;
            BloodFX.Burst(transform.position + Vector3.up * 0.6f, new Color(0.45f, 0.07f, 0.05f), 16, 3f);
        }
    }

    /// <summary>Смерть: падение на бок, медленное погружение в землю, исчезновение.</summary>
    private void AnimateDeath()
    {
        _deathT += Time.deltaTime;
        float t = Mathf.Clamp01(_deathT / 0.5f);
        transform.rotation = Quaternion.Euler(0f, _yaw, 90f * t);

        if (_deathT > 0.6f)
            transform.position -= Vector3.up * 0.35f * Time.deltaTime;

        if (_deathT > 3f)
            Destroy(gameObject);
    }

    private static float DistanceFlat(Vector3 a, Vector3 b)
    {
        return new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}