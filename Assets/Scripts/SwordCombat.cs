using UnityEngine;

/// <summary>
/// Боевая система игрока: удар мечом на ЛКМ (конус перед игроком, 2 удара — волк),
/// здоровье игрока и смерть. Урон волкам и укус волков завязаны сюда.
/// </summary>
public class SwordCombat : MonoBehaviour
{
    [Header("Здоровье")]
    [SerializeField] private float maxHealth = 100f;

    [Header("Атака")]
    [SerializeField] private float attackDamage = 40f;     // 2 удара убивают волка (80 HP)
    [SerializeField] private float attackRange = 2.6f;
    [SerializeField] private float attackCooldown = 0.55f;
    [SerializeField] private float hitDelay = 0.16f;        // проверка попадания в середине удара

    public float Health { get; private set; }
    public float MaxHealth => maxHealth;

    private Samurai _samurai;
    private float _cooldown;
    private float _pendingHit = -1f;
    private bool _hitApplied;

    private void Awake()
    {
        Health = maxHealth;
        _samurai = GetComponent<Samurai>();
    }

    private void Update()
    {
        _cooldown -= Time.deltaTime;

        // Удар мечом
        if (Input.GetMouseButtonDown(0) && _cooldown <= 0f)
        {
            _cooldown = attackCooldown;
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

        foreach (var wolf in FindObjectsOfType<Wolf>())
        {
            if (wolf.IsDead) continue;

            Vector3 to = wolf.transform.position + Vector3.up * 0.5f - origin;
            float dist = to.magnitude;
            if (dist > attackRange) continue;

            // конус ~100° перед игроком
            if (Vector3.Dot(to.normalized, forward) < 0.15f) continue;

            wolf.TakeDamage(attackDamage, transform.position);
            GameAudio.PlayAt(wolf.transform.position + Vector3.up * 0.6f, GameAudio.Hit, 0.5f, Random.Range(0.9f, 1.1f));
        }

        // Бандиты: выше уровня игрока убить нельзя — урон блокируется
        foreach (var bandit in FindObjectsOfType<Bandit>())
        {
            if (bandit.IsDead) continue;

            Vector3 to = bandit.transform.position + Vector3.up * 1.0f - origin;
            float dist = to.magnitude;
            if (dist > attackRange + 0.4f) continue; // бандиты выше волков

            if (Vector3.Dot(to.normalized, forward) < 0.15f) continue;

            if (bandit.Level > GameProgress.PlayerLevel)
            {
                // Враг выше уровнем: не полный блок, а шанс урона —
                // чем больше разница уровней, тем ниже шанс (1/(diff+1))
                int diff = bandit.Level - GameProgress.PlayerLevel;
                float chance = 1f / (diff + 1f);
                if (Random.value > chance)
                {
                    ControlsHint.Notice($"Бандит ур. {bandit.Level} силённее вас (шанс удара {Mathf.RoundToInt(chance * 100f)}%)");
                    continue;
                }
            }

            bandit.TakeDamage(attackDamage, transform.position);
            GameAudio.PlayAt(bandit.transform.position + Vector3.up * 1.0f, GameAudio.Hit, 0.5f, Random.Range(0.9f, 1.1f));
        }
    }

    /// <summary>Урон игроку (вызывается волками/бандитами).</summary>
    public void TakeDamage(float amount)
    {
        Health = Mathf.Max(0f, Health - amount);
        GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.Thud, 0.45f, 1.15f);
    }
}