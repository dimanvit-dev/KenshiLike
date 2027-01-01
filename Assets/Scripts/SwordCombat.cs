using UnityEngine;

/// <summary>
/// Боевая система игрока: удар мечом на ЛКМ (конус перед игроком), здоровье и смерть.
/// Урон, задержка и дальность берутся из текущего оружия и статов (Equipment, Stats),
/// входящий урон гасят броня и стойкость, а навык меча повышает шанс пробить врага
/// выше уровнем. Добыча с бандитов пополняет рюкзак снаряжения.
/// </summary>
public class SwordCombat : MonoBehaviour
{
    [Header("Здоровье")]
    [SerializeField] private float baseHealth = 100f;
    [SerializeField] private float healthPerToughness = 8f;   // за уровень стойкости
    [SerializeField] private float healthPerPlayerLevel = 6f; // за уровень игрока (убитые бандиты)

    [Header("Удар")]
    [SerializeField] private float hitDelay = 0.16f;    // проверка попадания в середине замаха
    [SerializeField] private float attackAngleCos = -0.55f; // конус ~250°: мах задевает почти всё вокруг

    [Header("Опыт за бой")]
    [SerializeField] private float xpSwordHit = 6f;
    [SerializeField] private float xpStrengthHit = 3f;
    [SerializeField] private float xpSwordKill = 10f;
    [SerializeField] private float xpToughnessPerDamage = 0.5f;

    [Header("Естественное заживление")]
    [SerializeField] private float regenDelay = 6f;        // секунд без урона до начала
    [SerializeField] private float regenPerSecond = 1.2f;  // медленно, чтобы перевязка оставалась нужной

    private float _lastDamageTime;
    private float _lastHurtSfx;
    private bool _ignoreFacing;
    private float _blockStart = -10f;
    private bool _wasBlocking;

    /// <summary>Сколько ударов парировано (идеальный блок в первые 0.28 с).</summary>
    public int Parries { get; private set; }

    private Samurai _samurai;
    private float _cooldown;
    private float _pendingHit = -1f;
    private bool _hitApplied;
    private bool _heavy;
    private float _swingCutAt = -1f;   // M29: время свиста рубящего прохода
    private float _swimNoticeAt = -10f;
    private float _panicNoticeAt = -10f; // T-020: время последнего уведомления о панике
    private Knockout _knockout;

    public float Health { get; private set; }

    /// <summary>Блок (удержание C): меч поднят, входящий урон режется на 65%.</summary>
    public bool IsBlocking { get; private set; }

    /// <summary>Счётчик успешных попаданий (диагностика автопилота и баланса).</summary>
    public static int HitsLanded { get; private set; }

    /// <summary>T-309: для самопроверки MasteryTicker — искусственно увеличить счётчик попаданий.</summary>
    public static void DebugAddHits(int n) { HitsLanded += Mathf.Max(0, n); }

    // Диагностика конуса удара: видно, на каком шаге теряются цели
    public static int Attacks;
    public static int EnemiesInRange;
    public static int EnemiesInCone;

    // M28: счётчики для обучения в Долине новичка
    public static int HeavyAttacks { get; private set; }
    public static int BlockStarts { get; private set; }

    public float MaxHealth =>
        baseHealth
        + healthPerToughness * (Stats.Level(Stats.Kind.Toughness) - 1)
        + healthPerPlayerLevel * (GameProgress.PlayerLevel - 1);

    /// <summary>Урон удара: оружие × сила × бонус уровня игрока × поправка на рану руки, износ и заточку.</summary>
    /// <summary>T-307: шанс крита с учётом мастерства оружия.</summary>
    private float CritChanceNow => Mathf.Min(0.5f, Stats.CritChance + WeaponMastery.CritBonus(Equipment.WeaponId));

    public float AttackDamage => Equipment.Weapon.Damage * Stats.DamageMultiplier *
                                 (1f + 0.02f * (GameProgress.PlayerLevel - 1)) * Wounds.DamageMultiplier *
                                 Equipment.WeaponDamageMul * Equipment.WeaponSharpMul * WeaponMastery.DamageMultiplier(Equipment.WeaponId) *
                                 Equipment.WeaponQualityMul;

    /// <summary>Задержка удара: оружие × ловкость × вес брони × поправка на рану руки.</summary>
    public float AttackCooldown =>
        Mathf.Max(0.20f, Equipment.Weapon.Cooldown * Stats.CooldownMultiplier *
                         Equipment.Armor.CooldownMul * Wounds.CooldownMultiplier);

    public float AttackRange => Equipment.Weapon.Range * WeaponMastery.RangeMultiplier(Equipment.WeaponId);

    private void Awake()
    {
        Equipment.EnsureDefaults();
        Health = MaxHealth;
        _samurai = GetComponent<Samurai>();
        _knockout = GetComponent<Knockout>();
    }

    private void Update()
    {
        _cooldown -= Time.deltaTime;

        // M29: свист клинка на рубящем проходе (замах 0.28 → проход): сильный удар — ниже и тяжелее
        if (_swingCutAt > 0f && Time.time >= _swingCutAt)
        {
            _swingCutAt = -1f;
            Vector3 cutPos = transform.position + transform.forward * 0.8f + Vector3.up;
            if (_heavy)
                GameAudio.PlayAt(cutPos, GameAudio.SwingHeavy, 0.78f, 0.82f);
            else
                GameAudio.PlayAt(cutPos, GameAudio.Swing, 0.50f, Random.Range(1.0f, 1.12f));
        }

        // Без сознания герой не действует: ни блока, ни ударов, ни реген
        if (Knockout.IsDowned)
        {
            IsBlocking = false;
            return;
        }

        // Блок: меч поднят, удар в это время не начинается
        IsBlocking = !InventoryUI.IsOpen && !CraftingUI.IsOpen && !BigMapUI.IsOpen && !DestinyBoardUI.IsOpen &&
                     !DialogueSystem.IsOpen && !QuestEditor.IsOpen &&
                     Health > 0f && Input.GetKey(KeyCode.C);

        // Окно идеального блока: 0.28 с с момента поднятия меча
        if (IsBlocking && !_wasBlocking) { _blockStart = Time.time; BlockStarts++; }
        _wasBlocking = IsBlocking;


        // Удар мечом (ЛКМ); автопилот вызывает TryAttack напрямую.
        // При открытом инвентаре ЛКМ работает как «взять предмет», а не удар.
        if (Input.GetMouseButtonDown(0) && !IsBlocking &&
            !InventoryUI.IsOpen && !CraftingUI.IsOpen && !BigMapUI.IsOpen && !DestinyBoardUI.IsOpen &&
            !DialogueSystem.IsOpen && !QuestEditor.IsOpen)
            TryAttack();

        // X — сильный удар: медленнее, но в 1.8 раза больнее
        if (Input.GetKeyDown(KeyCode.X) && !IsBlocking &&
            !InventoryUI.IsOpen && !CraftingUI.IsOpen && !BigMapUI.IsOpen && !DestinyBoardUI.IsOpen &&
            !DialogueSystem.IsOpen && !QuestEditor.IsOpen)
            TryAttack(false, true);

        // Естественное заживление: медленно восстанавливается, если долго не били.
        // На голодный желудок раны не затягиваются (Hunger).
        if (Health > 0f && Health < MaxHealth && Time.time - _lastDamageTime > regenDelay)
            Health = Mathf.Min(MaxHealth, Health + regenPerSecond * Hunger.RegenMultiplier * Temperature.RegenMultiplier * Artifacts.RegenMultiplier * Dampness.RegenMultiplier * Time.deltaTime); // T-021: простуда ×0.5; T-029: артефакты; T-054: сырость

        // Проверка попадания, когда меч проходит сквозь цель
        if (_pendingHit >= 0f)
        {
            _pendingHit -= Time.deltaTime;
            if (_pendingHit <= 0f && !_hitApplied)
            {
                _hitApplied = true;
                ApplyAttack();
            }
        }
    }

    /// <summary>
    /// Начать удар, если оружие готово (ЛКМ и автопилот используют один путь).
    /// ignoreFacing — автопилот уже развернул корпус к цели, конус не нужен.
    /// Возвращает false, если удар ещё на перезарядке.
    /// </summary>
    public bool TryAttack(bool ignoreFacing = false, bool heavy = false)
    {
        if (_cooldown > 0f) return false;

        // T-020: паника — герой отказывается драться (удары блокируются)
        if (HeroMood.IsPanicking)
        {
            if (Time.time - _panicNoticeAt > 1.5f)
            {
                _panicNoticeAt = Time.time;
                ControlsHint.Notice("Герой в панике — не может драться!");
            }
            return false;
        }

        // В глубокой воде мечом не размахнуться (Kenshi: сначала выбирайся на берег)
        if (PlayerController.Swimming)
        {
            if (Time.time - _swimNoticeAt > 1.5f)
            {
                _swimNoticeAt = Time.time;
                ControlsHint.Notice("В воде не до удара — нужно выйти на берег");
            }
            return false;
        }

        _heavy = heavy;
        if (heavy) HeavyAttacks++; // M28: шаг обучения «Сильный удар»
        float duration = Mathf.Clamp(AttackCooldown * (heavy ? 1.35f : 1f), 0.32f, 0.95f);
        _cooldown = duration * (heavy ? 1.35f : 1f);
        _pendingHit = _samurai != null ? duration * Samurai.HitPhase : hitDelay * (heavy ? 1.35f : 1f);
        _hitApplied = false;
        _ignoreFacing = ignoreFacing;

        if (_samurai != null) _samurai.TriggerAttack(duration, heavy);
        // M29: тихий вдох замаха; основной свист — на рубящем проходе (см. Update), у сильного удара свой клип
        _swingCutAt = Time.time + duration * 0.28f;
        GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.Swing,
                         heavy ? 0.30f : 0.22f, heavy ? 0.78f : Random.Range(1.15f, 1.25f));
        return true;
    }

    /// <summary>Лечение (перевязка): не поднимает здоровье выше текущего максимума.</summary>
    public void Heal(float amount)
    {
        amount *= FactionMembership.HealMul; // T-059: отшельники +25% лечения
        Health = Mathf.Min(MaxHealth, Health + Mathf.Max(0f, amount));
    }

    private void ApplyAttack()
    {
        Attacks++;
        int hitsBefore = HitsLanded;
        bool ignoreFacing = _ignoreFacing;
        _ignoreFacing = false;

        Vector3 origin = transform.position + Vector3.up * 0.9f;
        Vector3 forward = Quaternion.Euler(0f, transform.eulerAngles.y, 0f) * Vector3.forward;

        float damage = AttackDamage * (_heavy ? 1.8f : 1f) * HeroMood.DamageMultiplier * Artifacts.DamageMultiplier; // T-020: ярость ×1.3; T-029: артефакты
        float range = AttackRange + (_heavy ? 0.95f : 0.65f);   // сильный удар шире

        foreach (var wolf in FindObjectsOfType<Wolf>())
        {
            if (wolf.IsDead) continue;

            // Дистанция по горизонтали: на склоне/ступени разница высот не должна «съедать» удар
            Vector3 to = wolf.transform.position - origin;
            to.y = 0f;
            if (to.magnitude > range) continue;
            EnemiesInRange++;
            // вплотную удар задевает независимо от направления, дальше — по конусу
            bool pointBlank = to.magnitude < 1.6f;
            if (!ignoreFacing && !pointBlank && Vector3.Dot(to.normalized, forward) < attackAngleCos) continue;
            EnemiesInCone++;

            // M24: удар в спину из скрытности — усиленный урон
            float wolfDealt = Stealth.IsBackstab(transform, wolf.transform)
                ? Stealth.RegisterBackstab(damage, wolf.transform) : damage;
            bool wolfAlive = !wolf.IsDead;
            wolf.TakeDamage(wolfDealt, transform.position);
            HitsLanded++;
            Equipment.WearWeapon(0.0035f);
            // M29: удар по плоти — глухой шлепок; добитый волк — визг
            GameAudio.PlayAt(wolf.transform.position + Vector3.up * 0.6f, GameAudio.FleshHit, 0.62f, Random.Range(0.92f, 1.08f));
            if (wolfAlive && wolf.IsDead)
                GameAudio.PlayAt(wolf.transform.position + Vector3.up * 0.7f, GameAudio.WolfYelp, 0.65f, Random.Range(0.9f, 1.1f));
            DamagePopup.Show(wolf.transform.position + Vector3.up * 0.8f, wolfDealt, wolfDealt > damage);
            ThirdPersonCamera.Shake(0.05f);

            Stats.AddXp(Stats.Kind.SwordSkill, xpSwordHit * 0.7f);
            Stats.AddXp(Stats.Kind.Strength, xpStrengthHit * 0.6f);
        }

        // Бандиты: враг выше уровнем бьётся с шансом, который повышает навык меча
        foreach (var bandit in FindObjectsOfType<Bandit>())
        {
            if (bandit.IsDead) continue;

            Vector3 to = bandit.transform.position - origin;
            to.y = 0f;
            if (to.magnitude > range + 0.2f) continue; // бандиты выше волков
            EnemiesInRange++;
            // вплотную удар задевает независимо от направления, дальше — по конусу
            bool pointBlank = to.magnitude < 1.6f;
            if (!ignoreFacing && !pointBlank && Vector3.Dot(to.normalized, forward) < attackAngleCos) continue;
            EnemiesInCone++;

            int diff = bandit.Level - GameProgress.PlayerLevel;
            if (diff > 0)
            {
                // Шанс пробить врага выше уровнем: база 50% + 6% за уровень меча + бонус за разницу.
                // Урон при попадании полный — ограничение только на шанс.
                float chance = Mathf.Clamp01(0.50f + 0.06f * (Stats.Level(Stats.Kind.SwordSkill) - 1) + 0.12f / (diff + 1f));
                if (Random.value > chance)
                {
                    ControlsHint.Notice(
                        $"Бандит ур. {bandit.Level} сильнее вас (шанс удара {Mathf.RoundToInt(chance * 100f)}%, навык меча ур. {Stats.Level(Stats.Kind.SwordSkill)})");
                    continue;
                }
            }

            bool crit = Random.value < CritChanceNow;
            float dealt = crit ? damage * 1.6f : damage;
            // M24: удар в спину из скрытности — усиленный урон
            bool backstab = Stealth.IsBackstab(transform, bandit.transform);
            if (backstab) dealt = Stealth.RegisterBackstab(dealt, bandit.transform);

            // T-102: обезоруживание — сильный удар/крит могут выбить оружие
            if (!bandit.IsDisarmed && Disarm.DisarmRoll(bandit.gameObject, gameObject, _heavy, false, crit))
                dealt *= 0.7f; // обезоруженный бандит получает меньше урона (далее — кулаки)

            bool wasAlive = !bandit.IsDead;
            bandit.TakeDamage(dealt, transform.position, true);
            float stunSec = WeaponMastery.StaggerSeconds(Equipment.WeaponId);
            if (stunSec > 0f) bandit.Stagger(stunSec);
            HitsLanded++;
            Equipment.WearWeapon(0.0035f);
            DamagePopup.Show(bandit.transform.position + Vector3.up * 1.4f, dealt, crit || backstab);
            ThirdPersonCamera.Shake(crit ? 0.12f : 0.06f);
            // M29: лязг брони + глухой удар по телу; смерть — предсмертный выдох
            GameAudio.PlayAt(bandit.transform.position + Vector3.up * 1.0f, GameAudio.Hit, 0.45f, Random.Range(0.95f, 1.1f));
            GameAudio.PlayAt(bandit.transform.position + Vector3.up * 0.9f, GameAudio.FleshHit, 0.38f, Random.Range(0.95f, 1.05f));
            if (wasAlive && bandit.IsDead)
                GameAudio.PlayAt(bandit.transform.position + Vector3.up * 1.1f, GameAudio.Death, 0.72f, Random.Range(0.9f, 1.05f));

            Stats.AddXp(Stats.Kind.SwordSkill, xpSwordHit);
            Stats.AddXp(Stats.Kind.Strength, xpStrengthHit);

            if (wasAlive && bandit.IsDead) OnBanditKilled(bandit);
        }

        // Роботы заброшенных руин (уровень 1..20): правило шанса то же, что у бандитов
        foreach (var robot in FindObjectsOfType<Robot>())
        {
            if (robot.IsDead) continue;

            Vector3 to = robot.transform.position - origin;
            to.y = 0f;
            if (to.magnitude > range + 0.2f) continue;
            EnemiesInRange++;
            bool pointBlank = to.magnitude < 1.6f;
            if (!ignoreFacing && !pointBlank && Vector3.Dot(to.normalized, forward) < attackAngleCos) continue;
            EnemiesInCone++;

            int diff = robot.Level - GameProgress.PlayerLevel;
            if (diff > 0)
            {
                float chance = Mathf.Clamp01(0.50f + 0.06f * (Stats.Level(Stats.Kind.SwordSkill) - 1) + 0.12f / (diff + 1f));
                if (Random.value > chance)
                {
                    ControlsHint.Notice(
                        $"Робот ур. {robot.Level} крепче вас (шанс удара {Mathf.RoundToInt(chance * 100f)}%, навык меча ур. {Stats.Level(Stats.Kind.SwordSkill)})");
                    continue;
                }
            }

            bool crit = Random.value < CritChanceNow;
            float dealt = crit ? damage * 1.6f : damage;
            // M24: удар в спину из скрытности — усиленный урон
            bool backstab = Stealth.IsBackstab(transform, robot.transform);
            if (backstab) dealt = Stealth.RegisterBackstab(dealt, robot.transform);

            bool robotAlive = !robot.IsDead;
            robot.TakeDamage(dealt, transform.position, true);
            float stunRob = WeaponMastery.StaggerSeconds(Equipment.WeaponId);
            if (stunRob > 0f) robot.Stagger(stunRob);
            HitsLanded++;
            Equipment.WearWeapon(0.0035f);
            DamagePopup.Show(robot.transform.position + Vector3.up * 1.5f, dealt, crit || backstab);
            ThirdPersonCamera.Shake(crit ? 0.12f : 0.06f);
            // M29: металлический лязг + короткий разряд робота
            GameAudio.PlayAt(robot.transform.position + Vector3.up * 1.0f, GameAudio.Hit, 0.5f, 0.75f);
            GameAudio.PlayAt(robot.transform.position + Vector3.up * 1.1f, GameAudio.RobotZap, 0.45f, Random.Range(0.95f, 1.08f));
            if (robotAlive && robot.IsDead)
                GameAudio.PlayAt(robot.transform.position + Vector3.up, GameAudio.RobotZap, 0.55f, 0.65f);

            Stats.AddXp(Stats.Kind.SwordSkill, xpSwordHit);
            Stats.AddXp(Stats.Kind.Strength, xpStrengthHit);
        }

        // Тренировочные манекены: урона не наносят, но опыт меча и силы капает
        foreach (var dummy in FindObjectsOfType<TrainingDummy>())
        {
            Vector3 to = dummy.transform.position - origin;
            to.y = 0f;
            if (to.magnitude > range + 0.3f) continue;
            bool pointBlank = to.magnitude < 1.6f;
            if (!ignoreFacing && !pointBlank && Vector3.Dot(to.normalized, forward) < attackAngleCos) continue;

            dummy.Hit(damage, transform.position);
            HitsLanded++;
            Equipment.WearWeapon(0.001f);   // тренировка тупит клинок слабее настоящего боя
            ThirdPersonCamera.Shake(0.03f);
        }
        // T-301/T-307: опыт ветки оружия за результативные попадания
        if (HitsLanded > hitsBefore)
            WeaponMastery.AddXpForWeapon(Equipment.WeaponId, 4f + damage * 0.05f);
    }

    /// <summary>M30: классический подъём уровня — лечение на +15 HP за уровень и уведомление (вызывает GameProgress.AddXp).</summary>
    public void NotifyLevelUp(int levels)
    {
        levels = Mathf.Max(1, levels);
        Health = Mathf.Min(MaxHealth, Health + 15f * levels);
        GameAudio.Play2D(GameAudio.LevelUp, 0.55f, 1f);
        ControlsHint.Notice($"Уровень {GameProgress.PlayerLevel}: +{15 * levels} HP, урон {AttackDamage:0} (опыт {GameProgress.Xp}/{GameProgress.XpForNext})");
        Debug.Log($"[Level] игрок {GameProgress.PlayerLevel} ур.: +{15 * levels} HP, урон {AttackDamage:0}, опыт {GameProgress.Xp}/{GameProgress.XpForNext}");
    }

    /// <summary>Убийство бандита: опыт меча и добыча снаряжения по его уровню.</summary>
    private void OnBanditKilled(Bandit bandit)
    {
        Stats.AddXp(Stats.Kind.SwordSkill, xpSwordKill);

        // M30: уровень и лечение от подъёма уровня теперь централизованы в GameProgress.AddXp → NotifyLevelUp
        string weaponId, armorId;
        Equipment.RollLoot(bandit.Level, out weaponId, out armorId);

        if (weaponId != null && Equipment.UnlockWeapon(weaponId))
            ControlsHint.Notice($"Добыча: {Equipment.WeaponName(weaponId)} (Tab — экипировать)");

        if (armorId != null && Equipment.UnlockArmor(armorId))
            ControlsHint.Notice($"Добыча: {Equipment.ArmorName(armorId)} (Tab — экипировать)");

        // Бинты — расходник для перевязки; без них лечение недоступно
        if (Random.value < 0.35f)
            Inventory.Add(Healing.BandageItem, Random.Range(1, 3), false);
    }

    /// <summary>Урон игроку (вызывается волками, бандитами и роботами): гасится бронёй и стойкостью.</summary>
    public void TakeDamage(float amount, GameObject source = null)
    {
        if (Health <= 0f) return;

        // Без сознания героя уже не добивают: грабят и уходят
        if (Knockout.IsDowned) return;

        // Уклонение (V): рывок с неуязвимостью — удар проходит мимо
        if (PlayerController.Invulnerable)
        {
            GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.Swing, 0.45f, 1.5f);
            BloodFX.Burst(transform.position + Vector3.up * 0.8f, new Color(0.75f, 0.70f, 0.55f), 5, 1.2f);
            return;
        }

        // Идеальный блок: меч поднят в последние 0.28 с — урон полностью парирован,
        // атакующий теряет равновесие.
        bool perfect = IsBlocking && Time.time - _blockStart <= 0.28f;

        _lastDamageTime = Time.time;
        if (Time.time - _lastHurtSfx > 0.45f && amount > 1f)
        {
            _lastHurtSfx = Time.time;
            GameAudio.PlayAt(transform.position + Vector3.up * 0.5f, GameAudio.Hurt, 0.42f, Random.Range(0.95f, 1.08f));
        }
        // T-302/T-308: мастерство брони усиливает защиту надетой брони
        float armorRed = Mathf.Min(0.75f, Equipment.Armor.Reduction * Equipment.ArmorReductionMul *
                                            ArmorMastery.ProtectionMultiplier(Equipment.ArmorId) * Equipment.ArmorQualityMul);
        float mitigation = (1f - armorRed) * Stats.DamageTakenMultiplier;
        if (IsBlocking) mitigation *= perfect ? 0f : 0.35f;
        float mitigated = amount * mitigation;
        Health = Mathf.Max(0f, Health - mitigated);

        // Смертельный удар в бою — нокаут (Kenshi), а не мгновенная смерть.
        // Компонент берём лениво: порядок AddComponent в бутстрапе не гарантирован.
        if (Health <= 0f && source != null)
        {
            if (_knockout == null) _knockout = GetComponent<Knockout>();
            if (_knockout != null && _knockout.Enter()) return;
        }

        int toughnessBefore = Stats.Level(Stats.Kind.Toughness);
        Stats.AddXp(Stats.Kind.Toughness, mitigated * xpToughnessPerDamage);
        ArmorMastery.AddXpForArmor(Equipment.ArmorId, mitigated * 0.35f);

        // Новый уровень стойкости немного лечит — иначе рост максимума не ощущается
        if (Stats.Level(Stats.Kind.Toughness) > toughnessBefore)
            Health = Mathf.Min(MaxHealth, Health + healthPerToughness);

        if (perfect)
        {
            Parries++;
            _blockStart = -10f;   // окно парирования закрывается до следующего подъёма меча
            if (source != null)
            {
                var bandit = source.GetComponent<Bandit>();
                if (bandit != null) bandit.Stagger(0.9f);
                var robot = source.GetComponent<Robot>();
                if (robot != null) robot.Stagger(0.9f);
            }
            ControlsHint.Notice("Парирование!");
            ThirdPersonCamera.Shake(0.20f);
            // M29: парирование — собственный высокий звон (а не удар молотом)
            GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.Parry, 0.85f, Random.Range(0.97f, 1.05f));
            BloodFX.Burst(transform.position + transform.forward * 0.7f + Vector3.up * 1.1f,
                          new Color(1f, 0.85f, 0.45f), 10, 2.2f);
        }
        else if (IsBlocking)
        {
            // Звон клинка: блок читается на слух
            GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.Hit, 0.6f, 1.35f);
            GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.Block, 0.5f, 1f);
            ThirdPersonCamera.Shake(0.04f);
        }
        else
        {
            GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.Thud, 0.45f, 1.15f);
            GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.FleshHit, 0.45f, 1.0f); // M29: плоть + глухой удар
            ThirdPersonCamera.Shake(0.10f);

            // Пропущенный тяжёлый удар может перебить руку или ногу (Kenshi)
            Wounds.TryWound(mitigated);
        }
    }

    /// <summary>Загруженное сохранение начинает бой с полным здоровьем нового максимума.</summary>
    public void RefillHealth() => Health = MaxHealth;

    /// <summary>Подъём после нокаута: часть максимума, а не полное здоровье.</summary>
    public void ReviveTo(float part)
    {
        Health = Mathf.Max(1f, MaxHealth * Mathf.Clamp01(part));
        _lastDamageTime = Time.time;
    }

    /// <summary>Истощение: здоровье уходит без ударов, брони и звуков (Hunger).</summary>
    public void Starve(float amount)
    {
        if (Health <= 0f) return;
        Health = Mathf.Max(0f, Health - Mathf.Max(0f, amount));
    }
}
