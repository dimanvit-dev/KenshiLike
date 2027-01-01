using UnityEngine;

/// <summary>
/// T-367 (HB19): экран убежища (F6) — OnGUI: вкладки «Модули / Рабочие / Склад / Содержание»,
/// постройка и апгрейд, наём, прогресс строительства, доход/расход.
/// Интегрируется с HideoutModules (T-362), HideoutWorkers (T-363), StashTabs (T-365), HideoutUpkeep (T-364).
/// </summary>
public class HideoutUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private enum Tab { Modules, Workers, Stash, Upkeep }
    private Tab _currentTab = Tab.Modules;

    private GUIStyle _titleStyle, _labelStyle, _buttonStyle, _dimStyle;
    private Vector2 _scrollPos;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F6))
        {
            IsOpen = !IsOpen;
            if (IsOpen) Cursor.lockState = CursorLockMode.None;
            else Cursor.lockState = CursorLockMode.Locked;
        }
    }

    private void OnGUI()
    {
        if (!IsOpen) return;
        EnsureStyles();

        float w = 600f;
        float h = Mathf.Min(500f, Screen.height - 40f);
        var panel = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);

        GUI.Box(panel, "", _dimStyle);
        GUI.Label(new Rect(panel.x, panel.y + 8f, w, 28f), "УБЕЖИЩЕ", _titleStyle);

        // Вкладки
        float tabY = panel.y + 40f;
        float tabW = w * 0.25f - 4f;
        DrawTabButton("Модули", Tab.Modules, new Rect(panel.x + 4f, tabY, tabW, 26f));
        DrawTabButton("Рабочие", Tab.Workers, new Rect(panel.x + tabW + 8f, tabY, tabW, 26f));
        DrawTabButton("Склад", Tab.Stash, new Rect(panel.x + tabW * 2 + 12f, tabY, tabW, 26f));
        DrawTabButton("Содержание", Tab.Upkeep, new Rect(panel.x + tabW * 3 + 16f, tabY, tabW, 26f));

        // Контент вкладки
        float contentY = tabY + 32f;
        float contentH = panel.height - (contentY - panel.y) - 8f;
        _scrollPos = GUI.BeginScrollView(new Rect(panel.x + 8f, contentY, w - 16f, contentH),
            _scrollPos, new Rect(0f, 0f, w - 32f, contentH + 200f));

        switch (_currentTab)
        {
            case Tab.Modules: DrawModulesTab(contentH); break;
            case Tab.Workers: DrawWorkersTab(contentH); break;
            case Tab.Stash: DrawStashTab(contentH); break;
            case Tab.Upkeep: DrawUpkeepTab(contentH); break;
        }

        GUI.EndScrollView();

        // Кнопка закрытия
        if (GUI.Button(new Rect(panel.xMax - 30f, panel.y + 8f, 22f, 22f), "X", _buttonStyle))
            IsOpen = false;
    }

    private void DrawTabButton(string label, Tab tab, Rect rect)
    {
        bool active = _currentTab == tab;
        var style = new GUIStyle(_buttonStyle);
        if (active) style.normal.textColor = Color.yellow;
        if (GUI.Button(rect, label, style)) _currentTab = tab;
    }

    private void DrawModulesTab(float contentH)
    {
        float y = 4f;
        GUI.Label(new Rect(0f, y, 560f, 22f), $"Убежище T{HideoutTiers.CurrentTier} · слоты модулей: {HideoutTiers.Bonuses(HideoutTiers.CurrentTier).moduleSlots}", _labelStyle);
        y += 28f;

        foreach (HideoutModules.ModuleKind kind in System.Enum.GetValues(typeof(HideoutModules.ModuleKind)))
        {
            var (name, goldCost, buildTime, requiredTier, effect) = HideoutModules.ModuleInfo(kind);
            int count = HideoutModules.ModuleCount(kind);
            string label = $"{name}: {goldCost} золота, {buildTime:0} с, тир {requiredTier} — {effect} (построено: {count})";
            GUI.Label(new Rect(0f, y, 440f, 22f), label, _labelStyle);
            bool canBuild = HideoutTiers.CurrentTier >= requiredTier && Inventory.Get("золото") >= goldCost;
            GUI.enabled = canBuild;
            if (GUI.Button(new Rect(450f, y, 100f, 22f), "Построить", _buttonStyle))
                HideoutModules.BuildModule(kind);
            GUI.enabled = true;
            y += 28f;
        }

        y += 8f;
        GUI.Label(new Rect(0f, y, 560f, 22f), $"Апгрейд убежища до T{HideoutTiers.CurrentTier + 1}", _labelStyle);
        y += 26f;
        var (woodReq, stoneReq, ironReq, fameReq) = HideoutTiers.Requirements(HideoutTiers.CurrentTier + 1);
        GUI.Label(new Rect(0f, y, 560f, 22f), $"Требования: дерево {woodReq}, камень {stoneReq}, железо {ironReq}, слава {fameReq}", _labelStyle);
        y += 26f;
        bool canUpgrade = HideoutTiers.CurrentTier < HideoutTiers.MaxTier &&
                          Inventory.Get("дерево") >= woodReq && Inventory.Get("камень") >= stoneReq &&
                          Inventory.Get("железо") >= ironReq && Reputation.Get(Faction.Neutral) >= fameReq;
        GUI.enabled = canUpgrade && HideoutTiers.CurrentTier < HideoutTiers.MaxTier;
        if (GUI.Button(new Rect(0f, y, 160f, 26f), "Улучшить убежище", _buttonStyle))
            HideoutTiers.UpgradeTier();
        GUI.enabled = true;
    }

    private void DrawWorkersTab(float contentH)
    {
        float y = 4f;
        int total = HideoutWorkers.TotalWorkers();
        int limit = HideoutTiers.Bonuses(HideoutTiers.CurrentTier).workerLimit;
        GUI.Label(new Rect(0f, y, 560f, 22f), $"Рабочие: {total}/{limit}", _labelStyle);
        y += 28f;

        foreach (HideoutWorkers.WorkerKind kind in System.Enum.GetValues(typeof(HideoutWorkers.WorkerKind)))
        {
            var (name, wage, food, workTime, produces) = HideoutWorkers.WorkerInfo(kind);
            int count = HideoutWorkers.WorkerCount(kind);
            string label = $"{name}: зарплата {wage}/день, еда {food}/день, цикл {workTime:0} с → {produces} (нанято: {count})";
            GUI.Label(new Rect(0f, y, 440f, 22f), label, _labelStyle);
            GUI.enabled = total < limit && Inventory.Get("золото") >= wage * 3;
            if (GUI.Button(new Rect(450f, y, 100f, 22f), "Нанять", _buttonStyle))
                HideoutWorkers.Hire(kind);
            GUI.enabled = true;
            y += 28f;
        }

        y += 8f;
        GUI.Label(new Rect(0f, y, 560f, 22f), "Увольнение:", _labelStyle);
        y += 26f;
        foreach (HideoutWorkers.WorkerKind kind in System.Enum.GetValues(typeof(HideoutWorkers.WorkerKind)))
        {
            int count = HideoutWorkers.WorkerCount(kind);
            if (count == 0) continue;
            var (name, _, _, _, _) = HideoutWorkers.WorkerInfo(kind);
            GUI.enabled = count > 0;
            if (GUI.Button(new Rect(0f, y, 200f, 22f), $"Уволить {name}", _buttonStyle))
                HideoutWorkers.Fire(kind);
            GUI.enabled = true;
            y += 26f;
        }
    }

    private void DrawStashTab(float contentH)
    {
        float y = 4f;
        GUI.Label(new Rect(0f, y, 560f, 22f), $"Общий вес на складе: {StashTabs.TotalWeight()}", _labelStyle);
        y += 28f;

        foreach (StashTabs.StashCategory category in System.Enum.GetValues(typeof(StashTabs.StashCategory)))
        {
            string catName = CategoryName(category);
            int capacity = StashTabs.Capacity(category);
            var contents = StashTabs.TabContents(category);
            GUI.Label(new Rect(0f, y, 560f, 22f), $"{catName}: лимит {capacity * 10}, предметов: {contents.Count}", _labelStyle);
            y += 24f;

            // Кнопка расширения
            GUI.enabled = Inventory.Get("дерево") >= 20 && Inventory.Get("камень") >= 10;
            if (GUI.Button(new Rect(450f, y - 24f, 100f, 22f), "Расширить", _buttonStyle))
                StashTabs.Expand(category);
            GUI.enabled = true;

            // Содержимое вкладки (первые 5 предметов)
            for (int i = 0; i < Mathf.Min(5, contents.Count); i++)
            {
                GUI.Label(new Rect(20f, y, 420f, 20f), contents[i], _labelStyle);
                y += 20f;
            }
            if (contents.Count > 5)
            {
                GUI.Label(new Rect(20f, y, 420f, 20f), $"... и ещё {contents.Count - 5}", _labelStyle);
                y += 20f;
            }
            y += 8f;
        }
    }

    private void DrawUpkeepTab(float contentH)
    {
        float y = 4f;
        int satisfaction = HideoutUpkeep.Satisfaction;
        int deficit = HideoutUpkeep.DaysWithDeficit;
        float risk = HideoutUpkeep.RebellionRisk();

        GUI.Label(new Rect(0f, y, 560f, 22f), $"Довольство жителей: {satisfaction}/100", _labelStyle);
        y += 26f;
        GUI.Label(new Rect(0f, y, 560f, 22f), $"Дней с дефицитом: {deficit}", _labelStyle);
        y += 26f;
        GUI.Label(new Rect(0f, y, 560f, 22f), $"Риск бунта: {risk:P0}", _labelStyle);
        y += 26f;
        GUI.Label(new Rect(0f, y, 560f, 22f), $"Всего уплачено на содержание: {HideoutUpkeep.TotalUpkeepPaid} золота", _labelStyle);
        y += 26f;
        GUI.Label(new Rect(0f, y, 560f, 22f), $"Бунтов произошло: {HideoutUpkeep.RebellionEvents}", _labelStyle);
        y += 32f;

        // Кнопка «Провести день содержания» (упрощённо — для теста/отладки)
        GUI.enabled = true;
        if (GUI.Button(new Rect(0f, y, 220f, 26f), "Провести день содержания", _buttonStyle))
            HideoutUpkeep.DailyUpkeep();
    }

    private string CategoryName(StashTabs.StashCategory category)
    {
        switch (category)
        {
            case StashTabs.StashCategory.Resources: return "Ресурсы";
            case StashTabs.StashCategory.Equipment: return "Снаряжение";
            case StashTabs.StashCategory.Food: return "Еда";
            case StashTabs.StashCategory.Trophies: return "Трофеи";
            default: return "???";
        }
    }

    private void EnsureStyles()
    {
        if (_titleStyle != null) return;
        _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        _titleStyle.normal.textColor = Color.white;
        _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        _labelStyle.normal.textColor = new Color(0.9f, 0.9f, 0.85f);
        _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 13 };
        _dimStyle = new GUIStyle();
        _dimStyle.normal.background = MakeTex(1, 1, new Color(0.1f, 0.1f, 0.12f, 0.95f));
    }

    private static Texture2D MakeTex(int w, int h, Color col)
    {
        var tex = new Texture2D(w, h);
        var pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = col;
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }
}