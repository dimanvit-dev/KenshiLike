using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Классический RPG-инвентарь (Tab): сетка слотов с процедурными иконками,
/// слоты «Оружие» и «Броня», перетаскивание предметов мышью, подсказки,
/// статы и горячие клавиши 1..5 / 6..0 / R / T.
/// Заменяет текстовую панель из ControlsHint; пока открыт — удар мечом блокируется.
/// </summary>
public class InventoryUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private const int Columns = 6;
    private const int Rows = 4;
    private const int SlotSize = 64;
    private const int Gap = 8;

    private enum Kind { Weapon, Armor, Misc }

    private struct Item
    {
        public string Key;      // id каталога или название расходника
        public string Id;       // для экипировки — id каталога
        public Kind Kind;
        public int Count;
    }

    private readonly List<Item> _items = new List<Item>();
    private int _hoverIndex = -1;
    private int _dragIndex = -1;
    private Vector2 _dragPos;
    private bool _hoverWeaponSlot, _hoverArmorSlot;

    private GUIStyle _title, _label, _small, _stat, _slotNumber;
    private Texture2D _slotTex, _slotHoverTex, _equipTex;

    private void Update()
    {
        if (MainMenu.IsOpen) { IsOpen = false; return; }

        if (Input.GetKeyDown(KeyCode.Tab))
        {
            IsOpen = !IsOpen;
            GameAudio.Play2D(IsOpen ? GameAudio.UiOpen : GameAudio.UiClose, 0.3f, 1f);
        }

        if (IsOpen) HandleHotkeys();
    }

    /// <summary>1..5 — оружие, 6..0 — броня, R/T — следующее.</summary>
    private static void HandleHotkeys()
    {
        for (int i = 0; i < 5; i++)
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
                EquipWeaponAt(i);

        for (int i = 0; i < 5; i++)
        {
            KeyCode key = i < 4 ? (KeyCode)((int)KeyCode.Alpha6 + i) : KeyCode.Alpha0;
            if (Input.GetKeyDown(key)) EquipArmorAt(i);
        }

        if (Input.GetKeyDown(KeyCode.R) && Equipment.CycleWeapon(1))
            ControlsHint.Notice($"Оружие: {Equipment.Weapon.Name}");

        if (Input.GetKeyDown(KeyCode.T) && Equipment.CycleArmor(1))
            ControlsHint.Notice($"Броня: {Equipment.Armor.Name}");
    }

    private static void EquipWeaponAt(int slot)
    {
        if (slot >= Equipment.OwnedWeapons.Count) return;
        string id = Equipment.OwnedWeapons[slot];
        if (Equipment.EquipWeapon(id))
            ControlsHint.Notice($"Надето: {Equipment.FindWeapon(id).Name}");
    }

    private static void EquipArmorAt(int slot)
    {
        if (slot >= Equipment.OwnedArmors.Count) return;
        string id = Equipment.OwnedArmors[slot];
        if (Equipment.EquipArmor(id))
            ControlsHint.Notice($"Надето: {Equipment.FindArmor(id).Name}");
    }

    // ---------------- сборка списка предметов ----------------

    private void Rebuild()
    {
        _items.Clear();

        foreach (var id in Equipment.OwnedWeapons)
            _items.Add(new Item { Key = id, Id = id, Kind = Kind.Weapon, Count = 1 });

        foreach (var id in Equipment.OwnedArmors)
            _items.Add(new Item { Key = id, Id = id, Kind = Kind.Armor, Count = 1 });

        foreach (var kv in Inventory.Entries)
        {
            if (kv.Key == "золото" || kv.Value <= 0) continue;
            _items.Add(new Item { Key = kv.Key, Kind = Kind.Misc, Count = kv.Value });
        }
    }

    // ---------------- отрисовка ----------------

    private void OnGUI()
    {
        if (!IsOpen) return;
        EnsureStyles();
        Rebuild();

        const float pw = 860f, ph = 560f;
        var panel = new Rect(Screen.width * 0.5f - pw * 0.5f, Screen.height * 0.5f - ph * 0.5f, pw, ph);
        GUI.Box(panel, "", _dimStyle());
        GUI.Label(new Rect(panel.x, panel.y + 8f, pw, 30f), "ИНВЕНТАРЬ", _title);

        // --- сетка рюкзака ---
        float gridX = panel.x + 24f;
        float gridY = panel.y + 50f;
        GUI.Label(new Rect(gridX, gridY - 20f, 300f, 20f), "РЮКЗАК", _label);
        gridY += 6f;

        int hover = -1;
        for (int i = 0; i < Columns * Rows; i++)
        {
            int col = i % Columns, row = i / Columns;
            var rect = new Rect(gridX + col * (SlotSize + Gap), gridY + row * (SlotSize + Gap), SlotSize, SlotSize);

            bool has = i < _items.Count;
            bool hovered = rect.Contains(Event.current.mousePosition);
            if (hovered) hover = i;

            GUI.DrawTexture(rect, hovered ? _slotHoverTex : _slotTex);
            if (!has) continue;

            var it = _items[i];
            GUI.DrawTexture(new Rect(rect.x + 6f, rect.y + 4f, rect.width - 12f, rect.height - 12f), ItemIcons.Get(it.Key));

            if (it.Count > 1)
                GUI.Label(new Rect(rect.xMax - 22f, rect.yMax - 20f, 20f, 18f), it.Count.ToString(), _slotNumber);

            // маркер надетого
            string equipped = it.Kind == Kind.Weapon ? Equipment.WeaponId : it.Kind == Kind.Armor ? Equipment.ArmorId : "";
            if (equipped == it.Id)
            {
                GUI.color = new Color(1f, 0.85f, 0.3f, 0.9f);
                GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 3f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            // номер горячей клавиши для экипировки
            int hotkey = HotkeyFor(i);
            if (hotkey > 0)
                GUI.Label(new Rect(rect.x + 4f, rect.y + 2f, 18f, 16f), hotkey.ToString(), _slotNumber);
        }
        _hoverIndex = hover;

        // --- слоты экипировки ---
        float eqX = panel.x + 24f + Columns * (SlotSize + Gap) + 24f;
        float eqY = gridY;
        GUI.Label(new Rect(eqX, gridY - 26f, 300f, 20f), "СНАРЯЖЕНИЕ", _label);

        var weaponRect = new Rect(eqX, eqY, 84f, 84f);
        var armorRect = new Rect(eqX + 100f, eqY, 84f, 84f);
        _hoverWeaponSlot = weaponRect.Contains(Event.current.mousePosition);
        _hoverArmorSlot = armorRect.Contains(Event.current.mousePosition);

        DrawEquipSlot(weaponRect, Equipment.WeaponId, "Оружие", _hoverWeaponSlot);
        DrawEquipSlot(armorRect, Equipment.ArmorId, "Броня", _hoverArmorSlot);

        var weapon = Equipment.Weapon;
        var armor = Equipment.Armor;
        float cd = Mathf.Max(0.2f, weapon.Cooldown * Stats.CooldownMultiplier * armor.CooldownMul);

        GUI.Label(new Rect(eqX, eqY + 92f, 420f, 20f),
            $"{Equipment.WeaponFullName(Equipment.WeaponId)}: урон {weapon.Damage * Stats.DamageMultiplier * (1f + 0.02f * (GameProgress.PlayerLevel - 1)) * Equipment.WeaponDamageMul * Equipment.WeaponSharpMul * Equipment.WeaponQualityMul:0}, " +
            $"задержка {cd:0.00} с" + (Equipment.WeaponSharpen > 0 ? $", заточка +{Equipment.WeaponSharpen * 5}%" : "") +
            (Equipment.WeaponQuality > 0 ? $", качество: {ItemQuality.Name(Equipment.WeaponQuality)}" : "") +
            (Equipment.WeaponEnchantLevel > 0 ? $", зачарование .{Equipment.WeaponEnchantLevel}" : ""), _stat);
        GUI.Label(new Rect(eqX, eqY + 114f, 420f, 20f),
            $"{armor.Name}: гасит {Mathf.Min(75f, armor.Reduction * Equipment.ArmorReductionMul * Equipment.ArmorQualityMul * 100f):0}% урона, ход ×{armor.MoveMul:0.00}" +
            (Equipment.ArmorQuality > 0 ? $", качество: {ItemQuality.Name(Equipment.ArmorQuality)}" : "") +
            (Equipment.ArmorEnchantLevel > 0 ? $", зачарование .{Equipment.ArmorEnchantLevel}" : ""), _stat);

        // Износ видно сразу: цифры процентов и цвет по состоянию
        float wDur = Equipment.WeaponDurability, aDur = Equipment.ArmorDurability;
        GUI.contentColor = wDur > 0.6f ? new Color(0.75f, 0.85f, 0.7f) : (wDur > 0.25f ? new Color(0.95f, 0.8f, 0.4f) : new Color(0.95f, 0.45f, 0.35f));
        GUI.Label(new Rect(eqX, eqY + 136f, 320f, 20f), $"Износ оружия: {wDur * 100f:0}%", _stat);
        GUI.contentColor = aDur > 0.6f ? new Color(0.75f, 0.85f, 0.7f) : (aDur > 0.25f ? new Color(0.95f, 0.8f, 0.4f) : new Color(0.95f, 0.45f, 0.35f));
        GUI.Label(new Rect(eqX + 170f, eqY + 136f, 320f, 20f), $"брони: {aDur * 100f:0}%", _stat);
        GUI.contentColor = Color.white;

        // --- статы ---
        float sy = eqY + 178f;
        GUI.Label(new Rect(eqX, sy, 320f, 20f), "СТАТЫ", _label);
        sy += 22f;
        foreach (Stats.Kind kind in System.Enum.GetValues(typeof(Stats.Kind)))
        {
            int lvl = Stats.Level(kind);
            string tail = Stats.IsMaxed(kind) ? "(максимум)" : $"опыт {Stats.XpOf(kind):0}/{Stats.XpToNext(kind):0}";
            GUI.Label(new Rect(eqX, sy, 330f, 20f), $"{Stats.Name(kind)}: ур. {lvl}  {tail}", _stat);
            sy += 20f;
        }

        sy += 8f;
        GUI.Label(new Rect(eqX, sy, 330f, 20f), $"Здоровье: {Mathf.RoundToInt(Health())}", _stat);
        sy += 20f;
        GUI.Label(new Rect(eqX, sy, 330f, 20f), $"Золото: {Inventory.Get("золото")}   |   Бинты: {Inventory.Get(Healing.BandageItem)}", _stat);

        // --- подсказка ---
        GUI.Label(new Rect(panel.x + 24f, panel.yMax - 28f, pw - 48f, 20f),
            "Перетащите оружие или броню в слот снаряжения   |   1..5 / 6..0 / R / T — быстрая смена   |   Tab — закрыть", _small);

        // --- drag & drop ---
        HandleDrag(panel, weaponRect, armorRect);
    }

    private void DrawEquipSlot(Rect rect, string itemId, string emptyLabel, bool hovered)
    {
        GUI.DrawTexture(rect, hovered ? _slotHoverTex : _equipTex);

        bool filled = !string.IsNullOrEmpty(itemId);
        if (filled)
            GUI.DrawTexture(new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, rect.height - 16f), ItemIcons.Get(itemId));
        else
            GUI.Label(rect, emptyLabel, _small);
    }

    private void HandleDrag(Rect panel, Rect weaponSlot, Rect armorSlot)
    {
        var e = Event.current;
        Vector2 mouse = e.mousePosition;

        if (e.type == EventType.MouseDown && e.button == 0)
        {
            if (_hoverIndex >= 0 && _hoverIndex < _items.Count)
            {
                _dragIndex = _hoverIndex;
                e.Use();
            }
        }
        else if (e.type == EventType.MouseUp && e.button == 0 && _dragIndex >= 0)
        {
            if (_dragIndex < _items.Count)
            {
                var it = _items[_dragIndex];
                if (it.Kind == Kind.Weapon && weaponSlot.Contains(mouse))
                    Equipment.EquipWeapon(it.Id);
                else if (it.Kind == Kind.Armor && armorSlot.Contains(mouse))
                    Equipment.EquipArmor(it.Id);
            }
            _dragIndex = -1;
            e.Use();
        }
        else if (e.type == EventType.MouseDown && e.button == 1)
        {
            // правый клик — надеть сразу
            if (_hoverIndex >= 0 && _hoverIndex < _items.Count)
            {
                var it = _items[_hoverIndex];
                if (it.Kind == Kind.Weapon) Equipment.EquipWeapon(it.Id);
                else if (it.Kind == Kind.Armor) Equipment.EquipArmor(it.Id);
                e.Use();
            }
        }

        // подсказка и «призрак» предмета под курсором
        if (_dragIndex >= 0 && _dragIndex < _items.Count && e.type != EventType.MouseUp)
        {
            var it = _items[_dragIndex];
            GUI.DrawTexture(new Rect(mouse.x - 26f, mouse.y - 26f, 52f, 52f), ItemIcons.Get(it.Key),
                ScaleMode.ScaleToFit, true);
        }

        if (_hoverIndex >= 0 && _hoverIndex < _items.Count && _dragIndex < 0)
            DrawTooltip(_items[_hoverIndex], mouse);
    }

    private void DrawTooltip(Item it, Vector2 mouse)
    {
        string text;
        Color nameColor = Color.white;
        switch (it.Kind)
        {
            case Kind.Weapon:
                var w = Equipment.FindWeapon(it.Id);
                int wq = Equipment.WeaponQualityOf(it.Id);
                // T-386: сравнение «лучше/хуже» с надетым оружием
                string wDelta = CompareWeapon(it.Id);
                text = $"{w.Name}\nурон {w.Damage:0}, задержка {w.Cooldown:0.00} с, дальность {w.Range:0.0} м" +
                       (wq > 0 ? $"\nкачество: {ItemQuality.Name(wq)}" : "") +
                       (wDelta.Length > 0 ? $"\n{wDelta}" : "");
                nameColor = ItemQuality.ColorOf(wq); // T-384: цвет имени по качеству
                break;
            case Kind.Armor:
                var a = Equipment.FindArmor(it.Id);
                int aq = Equipment.ArmorQualityOf(it.Id);
                // T-386: сравнение «лучше/хуже» с надетой бронёй
                string aDelta = CompareArmor(it.Id);
                text = $"{a.Name}\nгасит {a.Reduction * 100f:0}% урона, ход ×{a.MoveMul:0.00}" +
                       (aq > 0 ? $"\nкачество: {ItemQuality.Name(aq)}" : "") +
                       (aDelta.Length > 0 ? $"\n{aDelta}" : "");
                nameColor = ItemQuality.ColorOf(aq); // T-384: цвет имени по качеству
                break;
            default:
                text = $"{it.Key} ×{it.Count}";
                break;
        }

        var content = new GUIContent(text);
        Vector2 size = _tooltipStyle.CalcSize(content);
        var rect = new Rect(mouse.x + 18f, mouse.y + 18f, size.x + 16f, size.y + 10f);
        GUI.Box(rect, "", _dimStyle());
        // T-384: цвет всего текста тултипа по качеству (для оружия/брони)
        GUI.contentColor = nameColor;
        GUI.Label(new Rect(rect.x + 8f, rect.y + 5f, size.x, size.y), text, _tooltipStyle);
        GUI.contentColor = Color.white;
    }

    /// <summary>T-386 (HB23): сравнение «лучше/хуже» оружия с надетым: дельта урона.</summary>
    private static string CompareWeapon(string id)
    {
        string equippedId = Equipment.WeaponId;
        if (string.IsNullOrEmpty(equippedId) || id == equippedId) return "";
        var candidate = Equipment.FindWeapon(id);
        var equipped = Equipment.FindWeapon(equippedId);
        float delta = candidate.Damage - equipped.Damage;
        if (Mathf.Abs(delta) < 0.01f) return "= по урону как надетое";
        return delta > 0 ? $"↑ урон +{delta:0} лучше надетого" : $"↓ урон {delta:0} хуже надетого";
    }

    /// <summary>T-386 (HB23): сравнение «лучше/хуже» брони с надетой: дельта защиты.</summary>
    private static string CompareArmor(string id)
    {
        string equippedId = Equipment.ArmorId;
        if (string.IsNullOrEmpty(equippedId) || id == equippedId) return "";
        var candidate = Equipment.FindArmor(id);
        var equipped = Equipment.FindArmor(equippedId);
        float delta = (candidate.Reduction - equipped.Reduction) * 100f;
        if (Mathf.Abs(delta) < 0.5f) return "= по защите как надетая";
        return delta > 0 ? $"↑ защита +{delta:0}% лучше надетой" : $"↓ защита {delta:0}% хуже надетой";
    }

    private static int HotkeyFor(int index)
    {
        // оружие: 1..5, броня: 6..9 и 0 — по порядку в рюкзаке
        int weaponCount = Equipment.OwnedWeapons.Count;
        if (index < weaponCount && index < 5) return index + 1;
        int armorIndex = index - weaponCount;
        if (index >= weaponCount && index < weaponCount + Equipment.OwnedArmors.Count && armorIndex < 5)
            return armorIndex < 4 ? armorIndex + 6 : 0;
        return -1;
    }

    private static float Health()
    {
        var player = GameObject.Find("Player");
        var combat = player != null ? player.GetComponent<SwordCombat>() : null;
        return combat != null ? combat.Health : 0f;
    }

    // ---------------- стили ----------------

    private GUIStyle _tooltipStyle;
    private GUIStyle _dimCache;

    private GUIStyle _dimStyle()
    {
        if (_dimCache == null)
        {
            _dimCache = new GUIStyle();
            _dimCache.normal.background = MakeTex(new Color(0.06f, 0.05f, 0.04f, 0.92f));
        }
        return _dimCache;
    }

    private void EnsureStyles()
    {
        if (_title != null) return;

        _title = new GUIStyle(GUI.skin.label)
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperCenter
        };
        _title.normal.textColor = new Color(1f, 0.85f, 0.45f);

        _label = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
        _label.normal.textColor = new Color(1f, 0.82f, 0.35f);

        _stat = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        _stat.normal.textColor = new Color(0.92f, 0.92f, 0.88f);

        _small = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
        _small.normal.textColor = new Color(0.78f, 0.78f, 0.72f);

        _tooltipStyle = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        _tooltipStyle.normal.textColor = new Color(0.95f, 0.95f, 0.9f);

        _slotNumber = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.UpperLeft };
        _slotNumber.normal.textColor = new Color(1f, 0.9f, 0.6f);

        _slotTex = MakeTex(new Color(0.14f, 0.12f, 0.10f, 0.95f));
        _slotHoverTex = MakeTex(new Color(0.26f, 0.22f, 0.16f, 0.98f));
        _equipTex = MakeTex(new Color(0.20f, 0.17f, 0.12f, 0.98f));
    }

    private static Texture2D MakeTex(Color color)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }
}
