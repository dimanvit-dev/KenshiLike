using UnityEngine;

/// <summary>
/// Перевязка: клавиша H запускает лечение бинтом (канал 1.6 с). Бинт тратится только
/// при завершении, а полученный урон прерывает перевязку — как в Kenshi, где лечиться
/// под обстрелом нельзя. HP восстанавливает SwordCombat.Heal, предметы — Inventory.
/// </summary>
public class Healing : MonoBehaviour
{
    public const string BandageItem = "бинт";

    [SerializeField] private float healAmount = 40f;
    [SerializeField] private float channelSeconds = 1.6f;
    [SerializeField] private float cooldownSeconds = 1f;

    private SwordCombat _combat;
    private float _channel = -1f;
    private float _cooldown;
    private float _lastHealth;
    private GUIStyle _barStyle;

    public bool IsChanneling => _channel >= 0f;
    public float ChannelProgress => IsChanneling ? Mathf.Clamp01(_channel / channelSeconds) : 0f;

    /// <summary>M28: сколько перевязок завершено (шаг обучения «Перевязка»).</summary>
    public static int BandagesUsed { get; private set; }

    /// <summary>T-309: для самопроверки MasteryTicker — искусственно увеличить счётчик перевязок.</summary>
    public static void DebugAddBandages(int n) { BandagesUsed += Mathf.Max(0, n); }

    private void Awake()
    {
        _combat = GetComponent<SwordCombat>();
        _lastHealth = _combat != null ? _combat.Health : 0f;
    }

    private void Update()
    {
        _cooldown -= Time.deltaTime;
        if (_combat == null) return;

        // Урон во время перевязки сбивает её: бинт не тратится
        if (IsChanneling && _combat.Health < _lastHealth - 0.01f)
        {
            _channel = -1f;
            ControlsHint.Notice("Перевязку прервали!");
        }
        _lastHealth = _combat.Health;

        if (IsChanneling)
        {
            _channel += Time.deltaTime;
            if (_channel >= channelSeconds) Finish();
            return;
        }

        if (Input.GetKeyDown(KeyCode.H)) TryStart(false);
    }

    /// <summary>Можно ли начать перевязку прямо сейчас (без уведомлений — для автопилота).</summary>
    public bool CanStart() =>
        _combat != null &&
        !IsChanneling &&
        _cooldown <= 0f &&
        (_combat.Health < _combat.MaxHealth - 0.5f || Wounds.AnyWound) &&
        Inventory.Get(BandageItem) > 0;

    /// <summary>Начать перевязку. silent — не писать причину отказа (автопилот опрашивает сам).</summary>
    public bool TryStart(bool silent)
    {
        if (_combat == null || IsChanneling || _cooldown > 0f) return false;

        if (_combat.Health >= _combat.MaxHealth - 0.5f && !Wounds.AnyWound)
        {
            // M28: в обучении можно потренироваться перевязке и при полном здоровье (бинт расходуется)
            if (Tutorial.Active && !Tutorial.Has(TutorialStep.Bandage))
            {
                _channel = 0f;
                if (!silent) ControlsHint.Notice("Учебная перевязка...");
                return true;
            }
            if (!silent) ControlsHint.Notice("Вы не ранены");
            return false;
        }
        if (Inventory.Get(BandageItem) <= 0)
        {
            if (!silent) ControlsHint.Notice("Нет бинтов — они выпадают с бандитов");
            return false;
        }

        _channel = 0f;
        if (!silent) ControlsHint.Notice("Перевязка...");
        return true;
    }

    private void Finish()
    {
        _channel = -1f;
        _cooldown = cooldownSeconds;
        _combat.Heal(healAmount);
        Inventory.Remove(BandageItem, 1);
        BandagesUsed++; // M28: шаг обучения «Перевязка»
        GameAudio.PlayAt(transform.position, GameAudio.Heal, 0.5f, 1f); // шорох ткани и мягкий перезвон

        // Повязка заодно фиксирует перебитые конечности — иначе рана ноги
        // навсегда оставила бы героя хромающим без способа это исправить
        if (Wounds.AnyWound)
        {
            Wounds.CureAll();
            ControlsHint.Notice($"Раны перевязаны (+{healAmount:0} HP, конечности восстановлены)");
        }
        else
            ControlsHint.Notice($"Раны перевязаны (+{healAmount:0} HP)");

        // T-097: травма от падения/обморожения вылечена бинтами
        FallInjuries.NoteHealed();
    }

    /// <summary>Полоска перевязки внизу экрана: видно, что герой занят лечением.</summary>
    private void OnGUI()
    {
        if (!IsChanneling) return;

        if (_barStyle == null)
        {
            _barStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleCenter
            };
            _barStyle.normal.textColor = new Color(1f, 0.9f, 0.7f);
        }

        float w = 240f, h = 10f;
        float x = Screen.width * 0.5f - w * 0.5f;
        float y = Screen.height - 108f;

        GUI.Label(new Rect(x, y - 24f, w, 22f), "Перевязка", _barStyle);
        GUI.Box(new Rect(x, y, w, h), "");
        GUI.color = new Color(0.55f, 0.85f, 0.45f);
        GUI.DrawTexture(new Rect(x + 1f, y + 1f, (w - 2f) * ChannelProgress, h - 2f), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
