using UnityEngine;

/// <summary>
/// Панель крафта (K): список рецептов слева, материалы и результат справа.
/// Пока открыта, удар мечом и блок отключены; автопилот останавливается.
/// Рецепты и правила — в Crafting.cs.
/// </summary>
public class CraftingUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private int _selected;
    private Vector2 _listScroll;
    private CraftingStation _station;
    private Transform _player;
    private float _stationNoticeCooldown;

    private GUIStyle _title, _label, _small, _row, _desc, _button, _hint;
    private GUIStyle _panelStyle;
    private Texture2D _rowTex, _rowHoverTex, _rowActiveTex, _buttonTex, _buttonHoverTex, _white;

    private void Awake()
    {
        _white = new Texture2D(1, 1);
        _white.SetPixel(0, 0, Color.white);
        _white.Apply();

        // Для скриншотов и отладки: открыть панель сразу после запуска
        foreach (var arg in System.Environment.GetCommandLineArgs())
            if (arg == "-craft") IsOpen = true;
    }

    private bool _wasOpen;
    private bool _refining;
    private int _refKind, _refTier = 1;
    private string _refMsg = "";

    private void Update()
    {
        if (MainMenu.IsOpen || ControlsHint.IsGameOver) { IsOpen = false; return; }

        // Ближайшая станция: от неё зависит, какие рецепты доступны
        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
        }
        if (_player != null)
        {
            var near = CraftingStation.Nearest(_player.position);
            if (near != _station)
            {
                _station = near;
                if (_station != null && _stationNoticeCooldown <= 0f)
                {
                    ControlsHint.Notice($"{_station.Name}: K — крафт");
                    _stationNoticeCooldown = 20f;
                }
            }
        }
        _stationNoticeCooldown -= Time.deltaTime;

        if (Input.GetKeyDown(KeyCode.K)) { IsOpen = !IsOpen; GameAudio.Play2D(IsOpen ? GameAudio.UiOpen : GameAudio.UiClose, 0.3f, 1f); }
        if (IsOpen && Input.GetKeyDown(KeyCode.F7)) _refining = !_refining;

        // При открытии выбираем первый доступный рядом рецепт — меньше кликов
        if (IsOpen && !_wasOpen) SelectFirstAvailable();
        _wasOpen = IsOpen;

        // Один экран за раз: Tab открывает инвентарь и закрывает крафт
        if (IsOpen && InventoryUI.IsOpen) IsOpen = false;
    }

    /// <summary>Первый рецепт, который можно создать у текущей станции; иначе первый в списке.</summary>
    private void SelectFirstAvailable()
    {
        for (int i = 0; i < Crafting.All.Length; i++)
            if (Crafting.CanCraft(Crafting.All[i], _station, out _)) { _selected = i; return; }
        _selected = 0;
    }

    private void OnGUI()
    {
        if (!IsOpen) return;
        EnsureStyles();

        float pw = Mathf.Min(820f, Screen.width - 40f);
        float ph = Mathf.Min(600f, Screen.height - 40f);
        var panel = new Rect((Screen.width - pw) * 0.5f, (Screen.height - ph) * 0.5f, pw, ph);
        GUI.Box(panel, "", _panelStyle);
        if (_refining) { DrawRefining(panel, pw, ph); return; }
        GUI.Label(new Rect(panel.x, panel.y + 8f, pw, 30f), "КРАФТ", _title);

        // Материалы под рукой
        GUI.Label(new Rect(panel.x + 16f, panel.y + 40f, pw - 32f, 22f),
            $"Железо: {Inventory.Get("железо")}   |   Ткань: {Inventory.Get("ткань")}   |   " +
            $"Верёвка: {Inventory.Get("верёвка")}   |   Шкуры: {Inventory.Get("шкура волка")}   |   " +
            $"Золото: {Inventory.Get("золото")}",
            _small);

        // Станция: где стоим и что здесь можно делать
        GUI.contentColor = _station != null ? new Color(0.72f, 0.9f, 0.65f) : new Color(0.95f, 0.72f, 0.42f);
        GUI.Label(new Rect(panel.x + 16f, panel.y + 64f, pw - 32f, 20f),
            _station != null
                ? $"{_station.Name} рядом: доступны рецепты для {(_station.Kind == CraftingStationKind.Anvil ? "наковальни" : "верстака")}"
                : "Нужен верстак или наковальня — они стоят в городах и лагерях",
            _small);
        GUI.contentColor = Color.white;

        // ----- список рецептов -----
        float listX = panel.x + 16f;
        float listY = panel.y + 96f;
        float listW = 330f;
        float rowH = 34f;
        float listH = ph - 96f - 52f;

        _listScroll = GUI.BeginScrollView(
            new Rect(listX, listY, listW, listH), _listScroll,
            new Rect(0f, 0f, listW - 20f, Crafting.All.Length * (rowH + 4f)));

        for (int i = 0; i < Crafting.All.Length; i++)
        {
            var r = Crafting.All[i];
            var rect = new Rect(0f, i * (rowH + 4f), listW - 20f, rowH);

            bool can = Crafting.CanCraft(r, _station, out _);
            bool owned = r.Kind != Crafting.ResultKind.Item && Crafting.IsOwned(r);
            bool selected = i == _selected;

            var style = selected ? _rowActiveTex : rect.Contains(Event.current.mousePosition) ? _rowHoverTex : _rowTex;
            GUI.DrawTexture(rect, style);

            GUI.contentColor = owned ? new Color(0.65f, 0.62f, 0.55f)
                             : can ? new Color(0.96f, 0.94f, 0.86f)
                             : new Color(0.68f, 0.58f, 0.48f);
            bool levelBlocked = !can && !owned && GameProgress.PlayerLevel < r.MinLevel;
            bool stationBlocked = !can && !owned && !levelBlocked && _station != null && _station.Kind != r.Station;
            string suffix = owned ? "  · есть"
                          : levelBlocked ? $"  · ур. {r.MinLevel}"
                          : stationBlocked ? (r.Station == CraftingStationKind.Anvil ? "  · наковальня" : "  · верстак")
                          : "";
            if (GUI.Button(rect, r.Name + suffix, _row))
                _selected = i;
            GUI.contentColor = Color.white;

            if (selected)
            {
                GUI.color = new Color(1f, 0.82f, 0.3f, 0.9f);
                GUI.DrawTexture(new Rect(rect.x, rect.y, 3f, rect.height), _white);
                GUI.color = Color.white;
            }
        }
        GUI.EndScrollView();

        // ----- выбранный рецепт -----
        if (_selected < 0 || _selected >= Crafting.All.Length) _selected = 0;
        var recipe = Crafting.All[_selected];

        float dx = listX + listW + 18f;
        float dw = panel.xMax - dx - 16f;

        var iconRect = new Rect(dx, listY, 64f, 64f);
        GUI.DrawTexture(iconRect, ItemIcons.Get(Crafting.ResultIconKey(recipe)));

        GUI.Label(new Rect(dx + 76f, listY - 2f, dw - 76f, 24f), recipe.Name, _label);
        GUI.Label(new Rect(dx + 76f, listY + 22f, dw - 76f, 44f), recipe.Description, _desc);

        float y = listY + 84f;
        GUI.Label(new Rect(dx, y, dw, 20f), "НУЖНО:", _label);
        y += 26f;

        foreach (var ing in recipe.Ingredients)
        {
            int have = Inventory.Get(ing.Item);
            bool ok = have >= ing.Count;
            GUI.contentColor = ok ? new Color(0.7f, 0.9f, 0.6f) : new Color(0.95f, 0.45f, 0.35f);
            GUI.Label(new Rect(dx, y, dw, 22f), $"{ing.Item}: {have} / {ing.Count}", _desc);
            GUI.contentColor = Color.white;
            y += 24f;
        }

        y += 8f;
        bool levelOk = GameProgress.PlayerLevel >= recipe.MinLevel;
        GUI.contentColor = levelOk ? new Color(0.75f, 0.85f, 0.7f) : new Color(0.95f, 0.5f, 0.4f);
        GUI.Label(new Rect(dx, y, dw, 22f), $"Уровень героя: {GameProgress.PlayerLevel} / {recipe.MinLevel}", _desc);
        GUI.contentColor = Color.white;

        y += 24f;
        bool stationOk = _station != null && _station.Kind == recipe.Station;
        GUI.contentColor = stationOk ? new Color(0.75f, 0.85f, 0.7f) : new Color(0.95f, 0.5f, 0.4f);
        GUI.Label(new Rect(dx, y, dw, 22f),
            $"Станок: {RecipeStationName(recipe)} — {(stationOk ? "рядом" : "подойдите")}", _desc);
        GUI.contentColor = Color.white;

        y += 30f;
        string reason;
        bool canCraft = Crafting.CanCraft(recipe, _station, out reason);
        GUI.Label(new Rect(dx, y, dw, 22f),
            canCraft ? $"Результат: {Crafting.ResultName(recipe)}" : reason, _small);

        // Заточка оружия: 2 железа + 30 золота, до +15% урона (наковальня или верстак)
        var sharpenRect = new Rect(dx, panel.yMax - 142f, 240f, 36f);
        bool canSharpen = _station != null && Equipment.WeaponSharpen < Equipment.MaxSharpen &&
                          Inventory.Get("железо") >= 2 && Inventory.Get("золото") >= 30;
        bool sharpenHover = sharpenRect.Contains(Event.current.mousePosition);
        GUI.DrawTexture(sharpenRect, sharpenHover && canSharpen ? _buttonHoverTex : _buttonTex);
        GUI.contentColor = canSharpen ? new Color(0.9f, 0.85f, 0.6f) : new Color(0.55f, 0.5f, 0.45f);
        GUI.enabled = canSharpen;
        if (GUI.Button(sharpenRect,
                $"Заточить: +{Equipment.WeaponSharpen * 5}% (2 железа, 30 зол.)", _button))
            Equipment.SharpenEquipped();
        GUI.enabled = true;
        GUI.contentColor = Color.white;

        // Кнопка «Создать» внизу справа
        var craftRect = new Rect(dx, panel.yMax - 96f, 240f, 42f);
        bool hover = craftRect.Contains(Event.current.mousePosition);
        GUI.DrawTexture(craftRect, hover && canCraft ? _buttonHoverTex : _buttonTex);
        GUI.contentColor = canCraft ? new Color(1f, 0.9f, 0.6f) : new Color(0.55f, 0.5f, 0.45f);
        GUI.enabled = canCraft;
        if (GUI.Button(craftRect, "СОЗДАТЬ", _button))
            Crafting.Craft(recipe, _station);
        GUI.enabled = true;
        GUI.contentColor = Color.white;

        // Ремонт надетого снаряжения: 2 железа, любая станция
        var repairRect = new Rect(dx + 254f, panel.yMax - 96f, 240f, 42f);
        bool repairable = _station != null &&
                          (Equipment.WeaponDurability < 0.999f || Equipment.ArmorDurability < 0.999f) &&
                          Inventory.Get("железо") >= 2;
        bool repairHover = repairRect.Contains(Event.current.mousePosition);
        GUI.DrawTexture(repairRect, repairHover && repairable ? _buttonHoverTex : _buttonTex);
        GUI.contentColor = repairable ? new Color(0.9f, 0.85f, 0.6f) : new Color(0.55f, 0.5f, 0.45f);
        GUI.enabled = repairable;
        if (GUI.Button(repairRect,
                $"Ремонт: {Equipment.Weapon.Name} {Equipment.WeaponDurability * 100f:0}% / " +
                $"{Equipment.Armor.Name} {Equipment.ArmorDurability * 100f:0}%", _button))
            Equipment.RepairEquipped();
        GUI.enabled = true;
        GUI.contentColor = Color.white;

        GUI.Label(new Rect(panel.x + 16f, panel.yMax - 30f, pw - 32f, 20f),
            "K — закрыть   |   станции есть в городах и лагерях   |   материалы: роботы, волки, торговцы",
            _hint);
    }

    private void DrawRefining(Rect panel, float pw, float ph)
    {
        GUI.Label(new Rect(panel.x, panel.y + 8f, pw, 30f), "ПЕРЕРАБОТКА", _title);
        GUI.Label(new Rect(panel.x + 16f, panel.y + 44f, pw - 32f, 22f),
            "2 сырья → 1 материал · бонус мастерства может дать +1 · F7 — назад к крафту", _small);
        string kind = TierResources.Kinds[_refKind];
        string raw = TierResources.Raw(kind, _refTier);
        string refined = TierResources.RefinedName(kind, _refTier);
        float y = panel.y + 86f;
        for (int i = 0; i < TierResources.Kinds.Length; i++)
        {
            if (i == _refKind) GUI.contentColor = new Color(1f, 0.85f, 0.4f);
            if (GUI.Button(new Rect(panel.x + 20f + i * 140f, y, 132f, 32f), TierResources.KindName(TierResources.Kinds[i]), _button))
                _refKind = i;
            GUI.contentColor = Color.white;
        }
        y += 46f;
        for (int t = 1; t <= TierResources.MaxTier; t++)
        {
            if (t == _refTier) GUI.contentColor = new Color(1f, 0.85f, 0.4f);
            if (GUI.Button(new Rect(panel.x + 20f + (t - 1) * 100f, y, 90f, 32f), "T" + t, _button))
                _refTier = t;
            GUI.contentColor = Color.white;
        }
        y += 56f;
        int haveRaw = Inventory.Get(raw);
        int can = Refining.MaxRefinable(kind, _refTier);
        GUI.Label(new Rect(panel.x + 20f, y, pw - 40f, 26f),
            $"{raw}: {haveRaw} → {refined}: {Inventory.Get(refined)}   ·   доступно: {can}", _label);
        y += 44f;
        if (GUI.Button(new Rect(panel.x + 20f, y, 180f, 40f), "Переработать ×1", _button) && Refining.Refine(kind, _refTier, 1)) _refMsg = "Готово";
        if (GUI.Button(new Rect(panel.x + 212f, y, 180f, 40f), "Переработать ×5", _button) && Refining.Refine(kind, _refTier, 5)) _refMsg = "Готово";
        if (GUI.Button(new Rect(panel.x + 404f, y, 200f, 40f), "Переработать всё", _button) && can > 0 && Refining.Refine(kind, _refTier, can)) _refMsg = "Готово";
        if (!string.IsNullOrEmpty(_refMsg))
            GUI.Label(new Rect(panel.x + 20f, y + 52f, pw - 40f, 22f), _refMsg, _small);
        GUI.Label(new Rect(panel.x + 16f, panel.yMax - 30f, pw - 32f, 20f),
            "F7 — переключить Крафт / Переработка   |   K — закрыть", _hint);
    }

        private static string RecipeStationName(Crafting.Recipe r) =>
        r.Station == CraftingStationKind.Anvil ? "наковальня" : "верстак";

    private void EnsureStyles()
    {
        if (_title != null) return;

        _panelStyle = new GUIStyle();
        _panelStyle.normal.background = MakeTex(new Color(0.07f, 0.06f, 0.05f, 0.95f));

        _title = new GUIStyle(GUI.skin.label)
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperCenter
        };
        _title.normal.textColor = new Color(1f, 0.85f, 0.45f);

        _label = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
        _label.normal.textColor = new Color(1f, 0.82f, 0.35f);

        _small = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
        _small.normal.textColor = new Color(0.82f, 0.8f, 0.72f);

        _desc = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
        _desc.normal.textColor = new Color(0.92f, 0.92f, 0.88f);

        _hint = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
        _hint.normal.textColor = new Color(0.7f, 0.68f, 0.6f);
        _hint.wordWrap = false;
        _hint.clipping = TextClipping.Overflow;

        _row = new GUIStyle(GUI.skin.button)
        {
            fontSize = 14,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(10, 8, 4, 4)
        };
        _row.normal.background = null;
        _row.hover.background = null;
        _row.active.background = null;
        _row.normal.textColor = Color.white;
        _row.hover.textColor = Color.white;
        _row.active.textColor = Color.white;

        _button = new GUIStyle(GUI.skin.button)
        {
            fontSize = 17,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        _button.normal.background = null;
        _button.hover.background = null;
        _button.active.background = null;
        _button.normal.textColor = new Color(1f, 0.9f, 0.6f);
        _button.hover.textColor = new Color(1f, 0.95f, 0.75f);

        _rowTex = MakeTex(new Color(0.15f, 0.13f, 0.10f, 0.95f));
        _rowHoverTex = MakeTex(new Color(0.25f, 0.21f, 0.15f, 0.98f));
        _rowActiveTex = MakeTex(new Color(0.32f, 0.26f, 0.16f, 0.98f));
        _buttonTex = MakeTex(new Color(0.30f, 0.22f, 0.12f, 0.98f));
        _buttonHoverTex = MakeTex(new Color(0.44f, 0.32f, 0.16f, 1f));
    }

    private static Texture2D MakeTex(Color c)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, c);
        tex.Apply();
        return tex;
    }
}
