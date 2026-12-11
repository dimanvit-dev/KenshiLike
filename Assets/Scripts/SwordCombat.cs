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
    [SerializeField] private float attackAngleCos = 0.15f; // конус ~100° перед игроком

    [Header("Опыт за бой")]
    [SerializeField] private float xpSwordHit = 6f;
    [SerializeField] private float xpStrengthHit = 3f;
    [SerializeField] private float xpSwordKill = 10f;
    [SerializeField] private float xpToughnessPerDamage = 0.5f;

    private Samurai _samurai;
    private float _cooldown;
    private float _pendingHit = -1f;
    private bool _hitApplied;

    public float Health { get; private set; }

    public float MaxHealth =>
        baseHealth
        + healthPerToughness * (Stats.Level(Stats.Kind.Toughness) - 1)
        + healthPerPlayerLevel * (GameProgress.PlayerLevel - 1);

    /// <summary>Урон удара: оружие × сила.</summary>
    public float AttackDamage => Equipment.Weapon.Damage * Stats.DamageMultiplier;

    /// <summary>Задержка удара: оружие × ловкость × вес брони.</summary>
    public float AttackCooldown =>
        Mathf.Max(0.20f, Equipment.Weapon.Cooldown * Stats.CooldownMultiplier * Equipment.Armor.CooldownMul);

    public float AttackRange => Equipment.Weapon.Range;

    private void Awake()
    {
        Equipment.EnsureDefaults();
        Health = MaxHealth;
        _samurai = GetComponent<Samurai>();
    }

    private void Update()
    {
        _cooldown -= Time.deltaTime;

        // Удар мечом
        if (Input.GetMouseButtonDown(0) && _cooldown <= 0f)
        {
            _cooldown = AttackCooldown;
            _pendingHit = hitDelay;
            _hitApplied = false;
            if (_samurai != null) _samurai.TriggerAttack();
        }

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

    private void ApplyAttack()
    {
        Vector3 origin = transform.position + Vector3.up * 0.9f;
        Vector3 forward = Quaternion.Euler(0f, transform.eulerAngles.y, 0f) * Vector3.forward;

        float damage = AttackDamage;
        float range = AttackRange;

        foreach (var wolf in FindObjectsOfType<Wolf>())
        {
            if (wolf.IsDead) continue;

            Vector3 to = wolf.transform.position + Vector3.up * 0.5f - origin;
            if (to.magnitude > range) continue;
            if (Vector3.Dot(to.normalized, forward) < attackAngleCos) continue;

            wolf.TakeDamage(damage, transform.position);
            GameAudio.PlayAt(wolf.transform.position + Vector3.up * 0.6f, GameAudio.Hit, 0.5f, Random.Range(0.9f, 1.1f));

            Stats.AddXp(Stats.Kind.SwordSkill, xpSwordHit * 0.7f);
            Stats.AddXp(Stats.Kind.Strength, xpStrengthHit * 0.6f);
        }

        // Бандиты: враг выше уровнем бьётся с шансом, который повышает навык меча
        foreach (var bandit in FindObjectsOfType<Bandit>())
        {
            if (bandit.IsDead) continue;

            Vector3 to = bandit.transform.position + Vector3.up * 1.0f - origin;
            if (to.magnitude > range + 0.4f) continue; // бандиты выше волков
            if (Vector3.Dot(to.normalized, forward) < attackAngleCos) continue;

            int diff = bandit.Level - GameProgress.PlayerLevel;
            if (diff > 0)
            {
                // Разница уровней даёт шанс 1/(diff+1), навык меча его повышает
                float chance = Mathf.Clamp01(1f / (diff + 1f) + Stats.BlockPierce);
                if (Random.value > chance)
                {
                    ControlsHint.Notice(
                        $"Бандит ур. {bandit.Level} сильнее вас (шанс удара {Mathf.RoundToInt(chance * 100f)}%, навык меча ур. {Stats.Level(Stats.Kind.SwordSkill)})");
                    continue;
                }
            }

            bool wasAlive = !bandit.IsDead;
            bandit.TakeDamage(damage, transform.position);
            GameAudio.PlayAt(bandit.transform.position + Vector3.up * 1.0f, GameAudio.Hit, 0.5f, Random.Range(0.9f, 1.1f));

            Stats.AddXp(Stats.Kind.SwordSkill, xpSwordHit);
            Stats.AddXp(Stats.Kind.Strength, xpStrengthHit);

            if (wasAlive && bandit.IsDead) OnBanditKilled(bandit);
        }
    }

    /// <summary>Убийство бандита: опыт меча и добыча снаряжения по его уровню.</summary>
    private void OnBanditKilled(Bandit bandit)
    {
        Stats.AddXp(Stats.Kind.SwordSkill, xpSwordKill);

        string weaponId, armorId;
        Equipment.RollLoot(bandit.Level, out weaponId, out armorId);

        if (weaponId != null && Equipment.UnlockWeapon(weaponId))
            ControlsHint.Notice($"Добыча: {Equipment.WeaponName(weaponId)} (Tab — экипировать)");

        if (armorId != null && Equipment.UnlockArmor(armorId))
            ControlsHint.Notice($"Добыча: {Equipment.ArmorName(armorId)} (Tab — экипировать)");
    }

    /// <summary>Урон игроку (вызывается волками и бандитами): гасится бронёй и стойкостью.</summary>
    public void TakeDamage(float amount)    {
        if (Health <= 0f) return;

        float mitigated = amount * (1f - Equipment.Armor.Reduction) * Stats.DamageTakenMultiplier;
        Health = Mathf.Max(0f, Health - mitigated);

        int toughnessBefore = Stats.Level(Stats.Kind.Toughness);
        Stats.AddXp(Stats.Kind.Toughness, mitigated * xpToughnessPerDamage);

        // Новый уровень стойкости немного лечит — иначе рост максимума не ощущается
        if (Stats.Level(Stats.Kind.Toughness) > toughnessBefore)
            Health = Mathf.Min(MaxHealth, Health + healthPerToughness);

        GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.Thud, 0.45f, 1.15f);
    }

    /// <summary>Загруженное сохранение начинает бой с полным здоровьем нового максимума.</summary>
    public void RefillHealth() => Health = MaxHealth;
}
