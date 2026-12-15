using UnityEngine;

/// <summary>
/// M28: костёр лагеря новичков. Мерцающий тёплый свет + регистрация огня (волки боятся огня).
/// F в 3 м от костра — отдых до утра: полное лечение, снятие ран, сытость −20 (как у костра лагеря).
/// Отдых отмечает шаг обучения «Отдых у костра».
/// </summary>
public class TutorialCampfire : MonoBehaviour
{
    private Light _light;
    private float _t;
    private Vector3 _firePos;

    private void Start()
    {
        _firePos = new Vector3(transform.position.x, WorldGenerator.Instance != null
            ? WorldGenerator.Instance.GetHeight(transform.position.x, transform.position.z)
            : transform.position.y, transform.position.z);

        _light = gameObject.AddComponent<Light>();
        _light.type = LightType.Point;
        _light.color = new Color(1f, 0.70f, 0.36f);
        _light.range = 12f;
        _light.intensity = 1.0f;
        _light.shadows = LightShadows.None;

        Torch.RegisterFire(_firePos);
    }

    private void OnDestroy()
    {
        Torch.UnregisterFire(_firePos);
    }

    private void Update()
    {
        _t += Time.deltaTime;
        if (_light != null)
        {
            float nightMul = DayNightCycle.IsNight ? 1.7f : 1f;
            _light.intensity = (1.0f + Mathf.Sin(_t * 11f) * 0.22f + Random.Range(-0.06f, 0.06f)) * nightMul;
            _light.range = DayNightCycle.IsNight ? 16f : 12f;
        }

        var player = GameObject.Find("Player");
        if (player == null) return;
        if (Input.GetKeyDown(KeyCode.F) && Vector3.Distance(player.transform.position, _firePos) < 3.2f)
            TryRestAtCampfire(player.transform.position);
    }

    /// <summary>Отдых у костра школы новичка: F в 3 м, врагов в 20 м нет → до утра, лечение, раны, сытость −20.</summary>
    public static bool TryRestAtCampfire(Vector3 heroPos)
    {
        GameObject fireGo = GameObject.Find("TutorialCampfire");
        if (fireGo == null) return false;
        float dx = heroPos.x - fireGo.transform.position.x;
        float dz = heroPos.z - fireGo.transform.position.z;
        if (dx * dx + dz * dz > 3.2f * 3.2f) return false;

        // Враги рядом не дают уснуть
        foreach (var b in Bandit.All)
        {
            if (b == null || b.IsDead || !b.Hostile) continue;
            if (Vector3.Distance(heroPos, b.transform.position) < 20f)
            {
                ControlsHint.Notice("Рядом враги — не до сна");
                return false;
            }
        }
        foreach (var w in FindObjectsOfType<Wolf>())
        {
            if (w == null || w.IsDead) continue;
            if (Vector3.Distance(heroPos, w.transform.position) < 15f)
            {
                ControlsHint.Notice("Рядом волки — не до сна");
                return false;
            }
        }

        DayNightCycle.SkipToMorning();
        var player = GameObject.Find("Player");
        if (player != null)
        {
            var combat = player.GetComponent<SwordCombat>();
            if (combat != null) combat.RefillHealth();
        }
        Wounds.CureAll();
        Hunger.Restore(Hunger.Value - 20f);
        Tutorial.MarkStep(TutorialStep.Rest);

        ControlsHint.Notice("Вы отдохнули у костра: утро, раны исцелены, сытость −20");
        Debug.Log("[TutorialCamp] отдых у костра школы новичка");
        return true;
    }
}
