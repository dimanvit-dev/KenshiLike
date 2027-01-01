using UnityEngine;

/// <summary>
/// Движение игрока в духе Kenshi: WASD относительно камеры,
/// CharacterController, бег на Shift, прыжок на Space.
/// Автопилот может подменить ввод своим вектором движения (SetExternalInput),
/// не дублируя физику и поворот персонажа.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Скорость")]
    [SerializeField] private float walkSpeed = 3.5f;
    [SerializeField] private float runSpeed = 7f;

    [Header("Поворот")]
    [SerializeField] private float rotationSpeed = 20f;

    [Header("Физика")]
    [SerializeField] private float gravity = -25f;
    [SerializeField] private float jumpHeight = 1.6f;

    [Header("Уклонение")]
    [SerializeField] private float dodgeSpeed = 9f;
    [SerializeField] private float dodgeDuration = 0.32f;
    [SerializeField] private float dodgeCooldown = 1.1f;

    [Header("Вода")]
    [SerializeField] private float swimSpeed = 2.2f;
    [SerializeField] private float swimRunSpeed = 3.4f;
    [SerializeField] private float swimDepthThreshold = 1.1f;   // глубже — уже плавание, мельче — брод
    [SerializeField] private float swimSurfaceOffset = 0.55f;   // голова над водой

    private float _swimPhase;

    /// <summary>Герой плывёт (глубина больше порога): медленнее, без ударов и уклонений.</summary>
    public static bool Swimming { get; private set; }

    /// <summary>0..1 скорость гребка — для анимации плавания.</summary>
    public static float SwimVisual { get; private set; }

    /// <summary>Глубина воды под героем в метрах (0 — сухо; для HUD и диагностики).</summary>
    public static float WaterDepth { get; private set; }

    private CharacterController _controller;
    private ThirdPersonCamera _camera;
    private WorldGenerator _world;
    private float _verticalVelocity;
    private float _dodgeTimer;
    private float _dodgeCd;
    private Vector3 _dodgeDir;
    private static PlayerController _instance;

    // M28: счётчики для обучения в Долине новичка (бег, прыжки, уклонения)
    public static int Sprints { get; private set; }
    public static int Jumps { get; private set; }
    public static int Dodges { get; private set; }
    private bool _wasSprinting;

    /// <summary>Неуязвимость на время уклонения (V).</summary>
    public static bool Invulnerable => _instance != null && _instance._dodgeTimer > 0f;

    /// <summary>0..1 для анимации: пик приседания в середине уклонения.</summary>
    public static float DodgeVisual
    {
        get
        {
            if (_instance == null || _instance._dodgeTimer <= 0f) return 0f;
            float k = 1f - Mathf.Clamp01(_instance._dodgeTimer / _instance.dodgeDuration);
            return Mathf.Sin(k * Mathf.PI);
        }
    }

    // Внешнее управление (автопилот): направление в мировых координатах
    private bool _external;
    private Vector3 _externalDir;
    private bool _externalRun;
    private bool _externalJump;
    private bool _externalDodge;
    private int _externalFrame = -10;
    private float _stuckTime;
    private int _faceLockFrame = -10;

    /// <summary>Автопилот задаёт движение напрямую, без привязки к камере.</summary>
    public void SetExternalInput(Vector3 worldDirection, bool run)
    {
        _external = true;
        _externalDir = new Vector3(worldDirection.x, 0f, worldDirection.z);
        _externalRun = run;
        _externalFrame = Time.frameCount;
    }

    public void ClearExternalInput()
    {
        _external = false;
        _externalDir = Vector3.zero;
        _externalRun = false;
    }

    /// <summary>Прыжок по требованию автопилота (перелезть камень, выйти из залипания).</summary>
    public void RequestJump() => _externalJump = true;

    /// <summary>M39: уклонение по требованию внешнего управления (бот-игрок); направление — из SetExternalInput.</summary>
    public void RequestDodge() => _externalDodge = true;

    /// <summary>Развернуть корпус в точку — автопилоту нужно лицо к цели, а не к движению.</summary>
    public void FaceTowards(Vector3 worldPoint)
    {
        Vector3 dir = worldPoint - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;

        Quaternion target = Quaternion.LookRotation(dir);
        // Автопилоту нужен точный разворот: сглаживание оставляем только ручному управлению
        transform.rotation = target;
        _faceLockFrame = Time.frameCount;

        FaceCalls++;
        FaceDebug = $"dir=({dir.x:0.00},{dir.z:0.00}) yaw={transform.eulerAngles.y:0}";
    }

    /// <summary>Сколько раз камера разворачивала героя вопреки автопилоту (диагностика).</summary>
    public static int CameraFacingOverrides { get; private set; }

    /// <summary>Диагностика разворотов автопилотом.</summary>
    public static int FaceCalls { get; private set; }
    public static string FaceDebug { get; private set; } = "";

    /// <summary>Последнее фактическое движение — для диагностики направления.</summary>
    public Vector3 LastMove { get; private set; }
    public float LastSpeed => LastMove.magnitude;

    /// <summary>Тяжёлая броня замедляет: MoveMul из каталога экипировки; рана ноги — сильнее.</summary>
    /// <summary>Множитель скорости от сытости.</summary>
    private static float SpeedMul()
    {
        var armor = Equipment.Armor;
        float armorMul = armor != null ? Mathf.Clamp(armor.MoveMul, 0.7f, 1.1f) : 1f;
        return armorMul * Wounds.MoveMultiplier * Hunger.MoveMultiplier * HeroMood.MoveMultiplier * Temperature.MoveMultiplier * Artifacts.SpeedMultiplier * Weight.SpeedMultiplier * MountCarry.SpeedMultiplier * Dampness.MoveMultiplier; // T-020: отчаяние ×0.7; T-021: холод ×0.85/0.7; T-029: артефакты; T-049: перегруз; T-054: сырость; T-336: маунт
    }

    /// <summary>Брод замедляет: по щиколотку почти нет, по пояс — вдвое (Kenshi без плавания).</summary>
    private static float WadingMul()
    {
        if (Swimming) return 1f;
        if (WaterDepth > 0.9f) return 0.52f;
        if (WaterDepth > 0.35f) return 0.74f;
        return 1f;
    }

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _instance = this;
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    private void Update()
    {
        // Без сознания герой лежит: ни движения, ни камеры-разворота
        if (Knockout.IsDowned)
        {
            Stealth.SetSneaking(false, transform.position);
            Stealth.Tick(Time.deltaTime);
            LastMove = Vector3.zero;
            return;
        }

        // Камеру ищем лениво — на случай порядка инициализации
        if (_camera == null)
            _camera = Camera.main != null ? Camera.main.GetComponent<ThirdPersonCamera>() : null;

        // Мир чанкенный и бесконечный: жёстких границ больше нет.
        // (Старый клэмп по WorldSize оставлен только как страховка от NaN-координат.)
        if (float.IsNaN(transform.position.x) || float.IsNaN(transform.position.z))
            _controller.Move(new Vector3(-transform.position.x, 0f, -transform.position.z));

        // Защита от «протухшего» внешнего ввода: автопилот обновляет его каждый кадр,
        // а порядок Update у компонентов не гарантирован — даём запас в два кадра,
        // иначе герой скользит по прошлому направлению («ходит задом наперёд»)
        if (_external && Time.frameCount - _externalFrame > 2)
        {
            _external = false;
            _externalDir = Vector3.zero;
            _externalRun = false;
        }

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        bool moving;
        Vector3 move = Vector3.zero;

        // На большой карте / экране Destiny Board герой стоит: ввод движения и прыжка игнорируется
        bool mapOpen = BigMapUI.IsOpen || DestinyBoardUI.IsOpen;
        if (mapOpen)
        {
            h = 0f;
            v = 0f;
            _external = false;
            _externalDir = Vector3.zero;
            _externalRun = false;
            _externalJump = false;
        }

        // Уклонение (V): рывок в сторону ввода, 0.32 с неуязвимости.
        // С перебитой ногой кувырок невозможен — клавиша отвечает отказом.
        _dodgeCd -= Time.deltaTime;
        bool dodgePressed = !mapOpen && (Input.GetKeyDown(KeyCode.V) || _externalDodge) &&
                            !InventoryUI.IsOpen && !CraftingUI.IsOpen && !DialogueSystem.IsOpen && !QuestEditor.IsOpen;
        _externalDodge = false;
        if (dodgePressed && Swimming)
        {
            ControlsHint.Notice("В воде не уклоняются");
            dodgePressed = false;
        }
        if (dodgePressed && !Wounds.CanDodge)
        {
            ControlsHint.Notice("Нога перебита — уклоняться нечем");
            dodgePressed = false;
        }
        if (dodgePressed && _dodgeCd <= 0f && _controller.isGrounded)
        {
            Vector3 dir = _external ? _externalDir : Vector3.zero;
            if (dir.sqrMagnitude < 0.01f && _camera != null)
            {
                Vector3 fwd = _camera.ForwardOnPlane;
                Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
                dir = fwd * v + right * h;
            }
            if (dir.sqrMagnitude < 0.01f) dir = -transform.forward;

            _dodgeDir = dir.normalized;
            _dodgeTimer = dodgeDuration;
            _dodgeCd = dodgeCooldown;
            Dodges++; // M28: шаг обучения «Уклонение»
            GameAudio.PlayAt(transform.position, GameAudio.Dodge, 0.38f, 1f);
            ThirdPersonCamera.Shake(0.05f);
        }

        if (_dodgeTimer > 0f)
        {
            _dodgeTimer -= Time.deltaTime;
            // M24: кувырок сбрасывает скрытность — после него герой снова в полный рост
            Stealth.SetSneaking(false, transform.position);
            Stealth.Tick(Time.deltaTime);
            transform.rotation = Quaternion.LookRotation(_dodgeDir);

            if (_controller.isGrounded) _verticalVelocity = -2f;
            else _verticalVelocity += gravity * Time.deltaTime;

            _controller.Move(_dodgeDir * dodgeSpeed * Weight.SpeedMultiplier * MountCarry.SpeedMultiplier * Time.deltaTime +
                             Vector3.up * _verticalVelocity * Time.deltaTime);
            LastMove = _dodgeDir * dodgeSpeed;
            return;
        }

        // ---- Вода: мельче порога — брод, глубже — плавание ----
        UpdateWater();

        if (Swimming)
        {
            Stealth.SetSneaking(false, transform.position);
            Stealth.Tick(Time.deltaTime);
            SwimUpdate(h, v, mapOpen);
            return;
        }
        SwimVisual = 0f;

        // M24: скрытность — удержание Ctrl (не в меню, не на карте, на земле).
        // Пока герой крадётся, он идёт вдвое медленнее, а враги замечают его вблизи.
        bool uiOpen = mapOpen || InventoryUI.IsOpen || CraftingUI.IsOpen ||
                      DialogueSystem.IsOpen || QuestEditor.IsOpen;
        bool wantSneak = !uiOpen && _controller.isGrounded &&
                         (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));
        Stealth.SetSneaking(wantSneak, transform.position);
        Stealth.Tick(Time.deltaTime);

        if (_external && !mapOpen)
        {
            moving = _externalDir.sqrMagnitude > 0.0001f;
            if (moving)
            {
                float speed = (_externalRun ? runSpeed : walkSpeed) * SpeedMul() * WadingMul() * Stealth.SpeedMultiplier;
                move = _externalDir.normalized * speed;
            }
        }
        else
        {
            moving = new Vector2(h, v).sqrMagnitude > 0.01f;
            float speed = ((Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                ? runSpeed : walkSpeed) * SpeedMul() * WadingMul() * Stealth.SpeedMultiplier;

            if (moving && _camera != null)
            {
                Vector3 forward = _camera.ForwardOnPlane;
                Vector3 right = new Vector3(forward.z, 0f, -forward.x);
                move = (forward * v + right * h).normalized * speed;
            }
        }

        // M28: бег для обучения (только обычный ввод, не автопилот)
        if (!_external && moving && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
        {
            if (!_wasSprinting) Sprints++;
            _wasSprinting = true;
        }
        else
        {
            _wasSprinting = false;
        }

        if (moving && move.sqrMagnitude > 0.0001f)
        {
            LastMove = move;

            // Разворачиваем персонажа в сторону движения
            var flat = new Vector3(move.x, 0f, move.z);
            if (flat.sqrMagnitude > 0.0001f)
            {
                Quaternion target = Quaternion.LookRotation(flat);
                if (_external)
                {
                    // Автопилот: точный разворот на цель; если в этом кадре вызван
                    // FaceTowards — не перебиваем его разворотом по движению
                    if (Time.frameCount != _faceLockFrame) transform.rotation = target;
                }
                else
                {
                    float t = 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime);
                    transform.rotation = Quaternion.Slerp(transform.rotation, target, t);
                }
            }

            _controller.Move(move * Time.deltaTime + Vector3.up * _verticalVelocity * Time.deltaTime);
        }
        else
        {
            LastMove = Vector3.zero;
            _controller.Move(Vector3.up * _verticalVelocity * Time.deltaTime);
        }

        // Стоя на месте герой всегда смотрит туда же, куда камера (вид от третьего лица).
        // Вынесено из ветки движения, чтобы разворот нельзя было случайно пропустить.
        if (!moving && !_external && _camera != null)
        {
            Vector3 f = _camera.ForwardOnPlane;
            if (f.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(new Vector3(f.x, 0f, f.z));
        }

        // Страховка от застревания: идём, а фактическая скорость ~0 — подталкиваем вверх
        if (moving && _controller.isGrounded && _controller.velocity.magnitude < 0.05f)
            _stuckTime += Time.deltaTime;
        else
            _stuckTime = 0f;

        if (_stuckTime > 1.2f)
        {
            _stuckTime = 0f;
            _controller.Move(Vector3.up * 0.4f);
            ControlsHint.Notice("Застрял — выбираюсь");
        }

        // Гравитация и прыжок (из скрытности не прыгают — сначала выпрямиться)
        if (_controller.isGrounded)        {
            // T-097: падение с высоты — травма (если падали с большой высоты)
            if (_verticalVelocity < -7f) GameAudio.PlayAt(transform.position, GameAudio.Land, Mathf.Clamp01(-_verticalVelocity / 18f) * 0.6f + 0.25f, 1f);
            if (_verticalVelocity < -15f) FallInjuries.NoteFall(-_verticalVelocity * -_verticalVelocity / (2f * -gravity));
            if (!mapOpen && !Stealth.IsSneaking && (Input.GetButtonDown("Jump") || _externalJump))
            {
                Jumps++; // M28: шаг обучения «Прыжок»
                GameAudio.PlayAt(transform.position, GameAudio.Jump, 0.35f, Random.Range(0.95f, 1.08f));
                _verticalVelocity = Mathf.Sqrt(2f * -gravity * jumpHeight);
            }
            else
                _verticalVelocity = -2f; // прижимаем к земле
            _externalJump = false;
        }
        else
        {
            _verticalVelocity += gravity * Time.deltaTime;
        }
    }

    /// <summary>Определяет, плывёт ли герой: глубина важнее уровня воды под ногами.</summary>
    private void UpdateWater()
    {
        var world = WorldGenerator.Instance;
        if (world == null)
        {
            Swimming = false;
            WaterDepth = 0f;
            return;
        }

        float depth = world.WaterDepthAt(transform.position.x, transform.position.z);
        WaterDepth = depth;

        // Плывём, только если герой уже под поверхностью и под ним достаточно воды
        bool inWater = transform.position.y < world.WaterLevel - 0.05f;
        bool swim = inWater && depth > swimDepthThreshold;

        if (swim != Swimming)
        {
            Swimming = swim;
            ControlsHint.Notice(swim ? "Глубоко — герой плывёт" : "Герой выбрался на берег");
        }
    }

    /// <summary>
    /// Плавание: горизонтальный гребок на пониженной скорости, тело держится у поверхности.
    /// Гравитация заменяется подъёмной силой, прыжок и уклонение недоступны.
    /// </summary>
    private void SwimUpdate(float h, float v, bool mapOpen)
    {
        var world = WorldGenerator.Instance;
        Vector3 dir = Vector3.zero;
        float speed = swimSpeed;

        if (_external && !mapOpen)
        {
            dir = _externalDir;
            speed = _externalRun ? swimRunSpeed : swimSpeed;
        }
        else if (!mapOpen && (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f))
        {
            if (_camera != null)
            {
                Vector3 fwd = _camera.ForwardOnPlane;
                Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
                dir = fwd * v + right * h;
            }
            else dir = new Vector3(h, 0f, v);
            speed = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                ? swimRunSpeed : swimSpeed;
        }

        speed *= SpeedMul();

        // Держимся у поверхности: голова над водой, ноги под ней
        float surfaceY = world != null ? world.WaterLevel - swimSurfaceOffset : transform.position.y;
        float vertical = Mathf.Clamp((surfaceY - transform.position.y) * 3.5f, -2.5f, 2.5f);
        _verticalVelocity = Mathf.Lerp(_verticalVelocity, vertical, 1f - Mathf.Exp(-6f * Time.deltaTime));

        if (dir.sqrMagnitude > 0.0001f)
        {
            dir = new Vector3(dir.x, 0f, dir.z).normalized;
            LastMove = dir * speed;
            _swimPhase += Time.deltaTime * (2.2f + speed * 0.9f);

            Quaternion target = Quaternion.LookRotation(dir);
            if (!_external || Time.frameCount != _faceLockFrame)
                transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime));

            _controller.Move((dir * speed + Vector3.up * _verticalVelocity) * Time.deltaTime);
        }
        else
        {
            LastMove = Vector3.zero;
            _swimPhase += Time.deltaTime * 1.2f;

            if (!_external && _camera != null)
            {
                Vector3 f = _camera.ForwardOnPlane;
                if (f.sqrMagnitude > 0.0001f)
                    transform.rotation = Quaternion.LookRotation(new Vector3(f.x, 0f, f.z));
            }

            _controller.Move(Vector3.up * _verticalVelocity * Time.deltaTime);
        }

        SwimVisual = Mathf.Clamp01(Mathf.Abs(Mathf.Sin(_swimPhase)));
        _externalJump = false;   // из воды не прыгают
    }
}
