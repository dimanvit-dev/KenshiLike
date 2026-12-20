using UnityEngine;

/// <summary>Шаги обучения в Долине новичка (M28).</summary>
public enum TutorialStep
{
    Move, Sprint, Jump, Attack, Heavy, Block, Dodge, Sneak, Eat, Bandage,
    Inventory, Craft, Map, Trade, Rest, Forage, Leave, Count
}

/// <summary>
/// M28: пошаговое обучение в Долине новичка. Панель слева сверху показывает текущий шаг и
/// подсказку, F4 — скрыть/показать. Шаги засчитываются по реальным действиям игрока
/// (счётчики боя, движения, скрытности, лечения, еды, UI, торговли, костра, травы).
/// Прогресс хранится маской в save.json; старые сохранения вне долины считаются пройденными.
/// </summary>
public class Tutorial : MonoBehaviour
{
    public const int TotalSteps = (int)TutorialStep.Count;
    public static int FullMask => (1 << TotalSteps) - 1;

    /// <summary>Маска пройденных шагов (бит = TutorialStep).</summary>
    public static int Mask { get; private set; }

    /// <summary>Обучение активно (новая игра в долине и не все шаги пройдены).</summary>
    public static bool Active { get; private set; }

    public static bool Completed => Mask == FullMask;
    public static bool PanelVisible => _panelVisible;

    public static int DoneCount
    {
        get
        {
            int n = 0;
            for (int i = 0; i < TotalSteps; i++) if ((Mask & (1 << i)) != 0) n++;
            return n;
        }
    }

    private static bool _panelVisible = true;
    private static bool _initialized;
    private static Vector3 _spawnPos;
    private static float _timer;
    private static Texture2D _boxTex, _white;

    private static readonly string[] Titles =
    {
        "Осмотреться", "Бег", "Прыжок", "Удар мечом", "Сильный удар", "Блок", "Уклонение",
        "Скрытность", "Еда", "Перевязка", "Инвентарь", "Крафт", "Карта мира", "Торговля",
        "Отдых у костра", "Лечебная трава", "За пределы долины"
    };

    private static readonly string[] Hints =
    {
        "WASD — идти · мышь/ПКМ/Q/E — камера · колесо — зум",
        "Shift + WASD — бежать",
        "Space — прыжок",
        "Подойди к манекену и нажми ЛКМ — удар мечом",
        "X — тяжёлый удар (×1.8 урона, медленнее)",
        "Удерживай C — блок; в первые 0.28 с удар парируется",
        "V — рывок-уклонение с неуязвимостью",
        "Удерживай Ctrl — красться; удар в спину ×2.2",
        "B — съесть паёк (сытость видна в HUD)",
        "H — перевязать раны бинтом (бинт тратится в конце)",
        "Tab — рюкзак, снаряжение и статы",
        "K — крафт: оружие, броня, бинты (у наковальни/верстака)",
        "N — большая карта мира (ЛКМ — метка)",
        "F у торговца — купить или продать",
        "F у костра — отдохнуть до утра: лечение, раны, сытость −20",
        "F у куста травы — +1 бинт",
        "Долина безопасна, но за её границей — настоящая пустошь"
    };

    public static string Title(TutorialStep s) => Titles[Mathf.Clamp((int)s, 0, Titles.Length - 1)];
    public static string Hint(TutorialStep s) => Hints[Mathf.Clamp((int)s, 0, Hints.Length - 1)];

    private void Update()
    {
        if (MainMenu.IsOpen) return;

        // F4 — скрыть/показать панель обучения
        if (Input.GetKeyDown(KeyCode.F4))
        {
            _panelVisible = !_panelVisible;
            ControlsHint.Notice(_panelVisible ? "Обучение: панель показана" : "Обучение: панель скрыта (F4 — вернуть)");
        }

        if (!_initialized || !Active || Completed) return;

        _timer -= Time.deltaTime;
        if (_timer > 0f) return;
        _timer = 0.2f;

        var player = GameObject.Find("Player");
        if (player == null) return;
        Vector3 p = player.transform.position;

        if (!Has(TutorialStep.Move))
        {
            float dx = p.x - _spawnPos.x, dz = p.z - _spawnPos.z;
            if (dx * dx + dz * dz > 4f * 4f) MarkStep(TutorialStep.Move);
        }
        if (!Has(TutorialStep.Sprint) && PlayerController.Sprints > 0) MarkStep(TutorialStep.Sprint);
        if (!Has(TutorialStep.Jump) && PlayerController.Jumps > 0) MarkStep(TutorialStep.Jump);
        if (!Has(TutorialStep.Attack) && TrainingDummy.TotalHits > 0) MarkStep(TutorialStep.Attack);
        if (!Has(TutorialStep.Heavy) && SwordCombat.HeavyAttacks > 0) MarkStep(TutorialStep.Heavy);
        if (!Has(TutorialStep.Block) && SwordCombat.BlockStarts > 0) MarkStep(TutorialStep.Block);
        if (!Has(TutorialStep.Dodge) && PlayerController.Dodges > 0) MarkStep(TutorialStep.Dodge);
        if (!Has(TutorialStep.Sneak) && (Stealth.SneaksStarted > 0 || Stealth.IsSneaking)) MarkStep(TutorialStep.Sneak);
        if (!Has(TutorialStep.Eat) && Hunger.MealsEaten > 0) MarkStep(TutorialStep.Eat);
        if (!Has(TutorialStep.Bandage) && Healing.BandagesUsed > 0) MarkStep(TutorialStep.Bandage);
        if (!Has(TutorialStep.Inventory) && InventoryUI.IsOpen) MarkStep(TutorialStep.Inventory);
        if (!Has(TutorialStep.Craft) && CraftingUI.IsOpen) MarkStep(TutorialStep.Craft);
        if (!Has(TutorialStep.Map) && BigMapUI.IsOpen) MarkStep(TutorialStep.Map);
        if (!Has(TutorialStep.Trade) && (Trader.Purchases > 0 || Trader.Sales > 0)) MarkStep(TutorialStep.Trade);
        if (!Has(TutorialStep.Forage) && Forage.Harvested > 0) MarkStep(TutorialStep.Forage);
        if (!Has(TutorialStep.Leave) && !BiomeMap.InStarterValley(p.x, p.z, 12f) && Mathf.Sqrt(p.x * p.x + p.z * p.z) > BiomeMap.ValleySafeRadius + 12f)
            MarkStep(TutorialStep.Leave);
    }

    public static bool Has(TutorialStep step) => (Mask & (1 << (int)step)) != 0;

    /// <summary>Отметить шаг пройденным (с уведомлением и логом).</summary>
    public static void MarkStep(TutorialStep step)
    {
        int bit = 1 << (int)step;
        if ((Mask & bit) != 0) return;
        Mask |= bit;

        int done = DoneCount;
        Debug.Log($"[Tutorial] шаг «{Title(step)}» пройден ({done}/{TotalSteps})");
        if (Completed)
        {
            Active = false;
            ControlsHint.Notice("Обучение завершено! Все азы пройдены — впереди большая пустошь");
            Debug.Log($"[Tutorial] обучение завершено: {TotalSteps}/{TotalSteps}");
        }
        else
        {
            ControlsHint.Notice($"Обучение: {Title(step)} — готово ({done}/{TotalSteps})");
        }
    }

    /// <summary>M28: шаг из сохранения (SaveSystem.Load).</summary>
    public static void LoadMask(int mask)
    {
        Mask = mask & FullMask;
    }

    /// <summary>M28: старт обучения после загрузки/новой игры (вызывает GameBootstrap).</summary>
    public static void OnGameStart(bool fresh)
    {
        var player = GameObject.Find("Player");
        _spawnPos = player != null ? player.transform.position : Vector3.zero;
        _timer = 0.5f;
        _initialized = true;

        if (fresh)
        {
            Mask = 0;
            Active = true;
            _panelVisible = true;
        }
        else
        {
            // Старое сохранение без маски обучения: если герой уже вне долины — обучение не навязываем
            Vector3 p = _spawnPos;
            if (Mask == 0 && !BiomeMap.InStarterValley(p.x, p.z, 0f)) Mask = FullMask;
            Active = !Completed;
        }
        Debug.Log($"[Tutorial] старт обучения: fresh={fresh}, mask={Mask}, шагов={DoneCount}/{TotalSteps}");
    }

    /// <summary>M28: пропустить обучение (из стартового меню или паузы).</summary>
    public static void Skip()
    {
        Mask = FullMask;
        Active = false;
        _panelVisible = false;
        ControlsHint.Notice("Обучение пропущено — впереди большая пустошь");
        Debug.Log($"[Tutorial] обучение пропущено: {DoneCount}/{TotalSteps}");
    }

    /// <summary>M28: самопроверка — мгновенно пройти все шаги (без уведомлений).</summary>
    public static void DebugCompleteAll()
    {
        Mask = FullMask;
        Active = false;
        Debug.Log($"[Tutorial] самопроверка: все шаги отмечены ({DoneCount}/{TotalSteps})");
    }

    /// <summary>M28: сброс маски (только для тестов).</summary>
    public static void DebugReset(int mask = 0)
    {
        LoadMask(mask);
        Active = !Completed;
    }

    private void OnGUI()
    {
        if (!_initialized || !Active || Completed || !_panelVisible || MainMenu.IsOpen) return;

        if (_boxTex == null)
        {
            _boxTex = new Texture2D(1, 1);
            _boxTex.SetPixel(0, 0, new Color(0.05f, 0.06f, 0.05f, 0.72f));
            _boxTex.Apply();
            _white = new Texture2D(1, 1);
            _white.SetPixel(0, 0, Color.white);
            _white.Apply();
        }

        TutorialStep current = TutorialStep.Count;
        TutorialStep next = TutorialStep.Count;
        for (int i = 0; i < TotalSteps; i++)
        {
            var s = (TutorialStep)i;
            if (Has(s)) continue;
            if (current == TutorialStep.Count) current = s;
            else if (next == TutorialStep.Count) { next = s; break; }
        }
        if (current == TutorialStep.Count) return;

        const float w = 372f;
        float h = next == TutorialStep.Count ? 98f : 116f;
        var panel = new Rect(16f, 118f, w, h);

        GUI.color = Color.white;
        GUI.DrawTexture(panel, _boxTex);

        var titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
        titleStyle.normal.textColor = new Color(0.85f, 0.92f, 0.55f);
        GUI.Label(new Rect(panel.x + 12f, panel.y + 7f, w - 24f, 20f),
            $"ОБУЧЕНИЕ · Долина новичка · {DoneCount}/{TotalSteps}", titleStyle);

        var stepStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
        stepStyle.normal.textColor = new Color(1f, 0.82f, 0.38f);
        GUI.Label(new Rect(panel.x + 12f, panel.y + 29f, w - 24f, 20f),
            $"▶ {Title(current)}", stepStyle);

        var hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.UpperLeft, wordWrap = true };
        hintStyle.normal.textColor = new Color(0.94f, 0.94f, 0.90f);
        GUI.Label(new Rect(panel.x + 22f, panel.y + 49f, w - 30f, 34f), Hint(current), hintStyle);

        if (next != TutorialStep.Count)
        {
            var nextStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.UpperLeft };
            nextStyle.normal.textColor = new Color(0.72f, 0.72f, 0.66f);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 84f, w - 24f, 18f), $"Далее: {Title(next)} · всего шагов: {TotalSteps} · F4 — скрыть", nextStyle);
        }
        else
        {
            var nextStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.UpperLeft };
            nextStyle.normal.textColor = new Color(0.72f, 0.72f, 0.66f);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 78f, w - 24f, 18f), "Последний шаг · F4 — скрыть", nextStyle);
        }
    }
}
