using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-018: Экран отряда — клавиша **O** открывает панель со списком спутников игрока:
/// роль в строю (фронт/тыл/стрелок), уровень, HP, раны руки/ноги (T-016), мораль (T-004),
/// класс бойца (щитоносец/копейщик/лучник/двуручник/сержант). Клавиши 1/2/3 назначают
/// роль выбранному спутнику (фронт/тыл/стрелок); стрелки ↑/↓ или клик мыши выбирают спутника.
/// Роль влияет на позицию следования спутника за героем (Bandit.UpdateCompanion).
/// </summary>
public class SquadScreen : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private static int _selected; // индекс выбранного спутника в списке

    private GUIStyle _title, _row, _small, _dim, _btn, _sel;

    private void Update()
    {
        if (MainMenu.IsOpen) { IsOpen = false; return; }

        if (Input.GetKeyDown(KeyCode.O) &&
            !InventoryUI.IsOpen && !CraftingUI.IsOpen && !BigMapUI.IsOpen &&
            !DialogueSystem.IsOpen && !QuestEditor.IsOpen && !AdventureStats.IsOpen &&
            !FactionJournal.IsOpen)
            IsOpen = !IsOpen;
    }

    private void OnGUI()
    {
        if (!IsOpen) return;
        EnsureStyles();

        var companions = Companion.Companions;
        // Чистка от уничтоженных/мёртвых
        for (int i = companions.Count - 1; i >= 0; i--)
            if (companions[i] == null || companions[i].IsDead) { if (_selected >= companions.Count) _selected = 0; }

        float w = 620f;
        float h = Mathf.Min(560f, Screen.height - 30f);
        var panel = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);

        GUI.Box(panel, "", _dim);
        GUI.Label(new Rect(panel.x, panel.y + 10f, w, 30f), "ОТРЯД", _title);

        float y = panel.y + 52f;

        if (companions.Count == 0)
        {
            GUI.Label(new Rect(panel.x + 22f, y, w - 44f, 22f), "Спутников нет. Наймите наёмника за золото (G рядом с кандидатом).", _small);
            y += 26f;
        }
        else
        {
            GUI.Label(new Rect(panel.x + 22f, y, w - 44f, 22f), "Спутники (1/2/3 — роль, ↑/↓ — выбор):", _row);
            y += 26f;

            for (int i = 0; i < companions.Count; i++)
            {
                var c = companions[i];
                if (c == null || c.IsDead) continue;

                bool sel = (i == _selected);
                var rowRect = new Rect(panel.x + 22f, y, w - 44f, 24f);
                if (sel) GUI.Box(rowRect, "", _sel);

                string roleName = RoleName(c.Role);
                string cls = ClassOf(c);
                string wounds = WoundsText(c);
                int morale = Companion.GetMorale(c);

                GUI.Label(new Rect(rowRect.x + 8f, rowRect.y, 150f, 22f),
                    $"{RoleMark(sel)}Спутник {i + 1} · ур.{c.Level}", _row);
                GUI.Label(new Rect(rowRect.x + 165f, rowRect.y, 90f, 22f),
                    $"HP {Mathf.CeilToInt(c.Health):0}/{Mathf.CeilToInt(c.HealthMax):0}", _row);
                GUI.Label(new Rect(rowRect.x + 260f, rowRect.y, 80f, 22f),
                    $" роль: {roleName}", _row);
                GUI.Label(new Rect(rowRect.x + 345f, rowRect.y, 90f, 22f),
                    $" {cls}", _row);
                GUI.Label(new Rect(rowRect.x + 440f, rowRect.y, 130f, 22f),
                    $" {wounds} · мораль {morale}", _small);

                y += 26f;
                if (y > panel.yMax - 80f) break;
            }
        }

        // Кнопки ролей для выбранного спутника
        y = panel.yMax - 64f;
        GUI.Label(new Rect(panel.x + 22f, y, w - 44f, 20f), "Роль выбранного спутника:", _row);
        y += 24f;
        if (companions.Count > 0 && _selected < companions.Count && companions[_selected] != null && !companions[_selected].IsDead)
        {
            float bw = 150f;
            if (GUI.Button(new Rect(panel.x + 22f, y, bw, 26f), "1 — Фронт", _btn))
                companions[_selected].SetRole(CompanionRole.Front);
            if (GUI.Button(new Rect(panel.x + 22f + bw + 8f, y, bw, 26f), "2 — Тыл", _btn))
                companions[_selected].SetRole(CompanionRole.Rear);
            if (GUI.Button(new Rect(panel.x + 22f + (bw + 8f) * 2f, y, bw, 26f), "3 — Стрелок", _btn))
                companions[_selected].SetRole(CompanionRole.Archer);

            // Клавиши 1/2/3 — быстрые роли
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
                companions[_selected].SetRole(CompanionRole.Front);
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
                companions[_selected].SetRole(CompanionRole.Rear);
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
                companions[_selected].SetRole(CompanionRole.Archer);
        }

        // Выбор спутника стрелками
        if (companions.Count > 0)
        {
            if (Input.GetKeyDown(KeyCode.UpArrow) && _selected > 0) _selected--;
            if (Input.GetKeyDown(KeyCode.DownArrow) && _selected < companions.Count - 1) _selected++;
            _selected = Mathf.Clamp(_selected, 0, companions.Count - 1);
        }

        GUI.Label(new Rect(panel.x, panel.yMax - 26f, w, 20f), "O — закрыть · ↑/↓ — выбор · 1/2/3 — роль", _small);
    }

    private static string RoleName(CompanionRole r)
        => r == CompanionRole.Front ? "фронт" : (r == CompanionRole.Rear ? "тыл" : "стрелок");

    private static string RoleMark(bool sel) => sel ? "▶ " : "  ";

    private static string ClassOf(Bandit c)
    {
        if (c.IsArcher) return "лучник";
        if (c.IsShieldbearer) return "щитоносец";
        if (c.IsSpearman) return "копейщик";
        if (c.IsTwoHander) return "двуручник";
        if (c.IsSergeant) return "сержант";
        if (c.IsBoss || c.IsChieftain) return "главарь";
        if (c.Demoralized) return "подавлен";
        return "боец";
    }

    private static string WoundsText(Bandit c)
    {
        int arm = c.ArmSev, leg = c.LegSev;
        if (arm <= 0 && leg <= 0) return "без ран";
        var parts = new List<string>();
        if (arm > 0) parts.Add($"рука {arm}");
        if (leg > 0) parts.Add($"нога {leg}");
        return "раны: " + string.Join(", ", parts);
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

        _row = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        _row.normal.textColor = new Color(0.92f, 0.91f, 0.86f);

        _small = new GUIStyle(GUI.skin.label) { fontSize = 13 };
        _small.normal.textColor = new Color(0.78f, 0.76f, 0.7f);

        _btn = new GUIStyle(GUI.skin.button) { fontSize = 14 };

        _sel = new GUIStyle();
        var bg = new Texture2D(1, 1);
        bg.SetPixel(0, 0, new Color(0.35f, 0.28f, 0.1f, 0.55f));
        bg.Apply();
        _sel.normal.background = bg;

        _dim = new GUIStyle();
        var bg2 = new Texture2D(1, 1);
        bg2.SetPixel(0, 0, new Color(0.05f, 0.04f, 0.03f, 0.93f));
        bg2.Apply();
        _dim.normal.background = bg2;
    }
}