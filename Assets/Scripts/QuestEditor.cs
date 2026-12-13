using System;
using UnityEngine;

/// <summary>
/// Инструмент создания и редактирования квестов и диалогов (F2).
/// Список квестов слева, поля выбранного — справа: тип задачи, цель, награды,
/// приветствие и тексты предложения/сдачи. «Сохранить» пишет quests.json рядом
/// с save.json; «Перезагрузить» перечитывает файл. Правки сразу видны в диалогах.
/// </summary>
public class QuestEditor : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private int _selected;
    private Vector2 _scroll;
    private GUIStyle _title, _label, _field, _button, _dim, _small;
    private string _status = "";

    private static readonly string[] Givers = { "any", "trader", "citizen" };
    private static readonly string[] Tasks = { "bandit", "wolf", "item", "deliver", "robot", "boss" };

    private void Update()
    {
        if (MainMenu.IsOpen) { IsOpen = false; return; }
        if (Input.GetKeyDown(KeyCode.F2))
        {
            IsOpen = !IsOpen;
            if (IsOpen) QuestDatabase.EnsureLoaded();
        }
    }

    private void OnGUI()
    {
        if (!IsOpen) return;
        EnsureStyles();
        QuestDatabase.EnsureLoaded();

        var panel = new Rect(60f, 50f, Screen.width - 120f, Screen.height - 100f);
        GUI.Box(panel, "", _dim);
        GUI.Label(new Rect(panel.x + 16f, panel.y + 8f, panel.width - 32f, 30f),
            "РЕДАКТОР КВЕСТОВ И ДИАЛОГОВ  (F2 — закрыть)", _title);

        float listW = 280f;
        var listRect = new Rect(panel.x + 16f, panel.y + 48f, listW, panel.height - 110f);
        GUILayout.BeginArea(listRect);
        _scroll = GUILayout.BeginScrollView(_scroll, false, true, GUILayout.Width(listW));
        for (int i = 0; i < QuestDatabase.All.Count; i++)
        {
            var q = QuestDatabase.All[i];
            string label = (i == _selected ? "▶ " : "   ") + q.id;
            if (GUILayout.Button(label, GUILayout.Height(26f))) _selected = i;
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        var buttonsY = panel.yMax - 54f;
        if (GUI.Button(new Rect(panel.x + 16f, buttonsY, 90f, 30f), "Новый"))
        {
            QuestDatabase.Add(new QuestDef());
            _selected = QuestDatabase.All.Count - 1;
            _status = "добавлен квест";
        }
        if (GUI.Button(new Rect(panel.x + 112f, buttonsY, 90f, 30f), "Удалить") && QuestDatabase.All.Count > 1)
        {
            QuestDatabase.Remove(QuestDatabase.All[_selected]);
            _selected = Mathf.Clamp(_selected, 0, QuestDatabase.All.Count - 1);
            _status = "удалён квест";
        }
        if (GUI.Button(new Rect(panel.x + 208f, buttonsY, 110f, 30f), "Сохранить"))
        {
            QuestDatabase.Save();
            _status = "сохранено в " + QuestDatabase.FilePath;
        }
        if (GUI.Button(new Rect(panel.x + 324f, buttonsY, 110f, 30f), "Перезагрузить"))
        {
            QuestDatabase.Load();
            _selected = 0;
            _status = "перечитано с диска";
        }

        GUI.Label(new Rect(panel.x + 450f, buttonsY + 4f, panel.width - 470f, 24f), _status, _small);

        // --- поля выбранного квеста ---
        if (QuestDatabase.All.Count == 0) return;
        _selected = Mathf.Clamp(_selected, 0, QuestDatabase.All.Count - 1);
        var quest = QuestDatabase.All[_selected];

        float fx = panel.x + listW + 40f;
        float fw = panel.width - listW - 60f;
        float y = panel.y + 52f;
        const float row = 30f;

        quest.id = Field(fx, ref y, fw, "id", quest.id);
        quest.title = Field(fx, ref y, fw, "Название", quest.title);

        Row(fx, ref y, fw, "Кто даёт", Givers, ref quest.giver);
        Row(fx, ref y, fw, "Тип задачи", Tasks, ref quest.task);

        if (quest.task == "item") quest.itemId = Field(fx, ref y, fw, "Предмет", quest.itemId);
        if (quest.task == "deliver") quest.cityName = Field(fx, ref y, fw, "Город", quest.cityName);

        quest.target = IntField(fx, ref y, fw, "Сколько нужно", quest.target);
        quest.rewardGold = IntField(fx, ref y, fw, "Награда (золото)", quest.rewardGold);
        quest.rewardItem = Field(fx, ref y, fw, "Награда (предмет)", quest.rewardItem);
        quest.greeting = Field(fx, ref y, fw, "Приветствие NPC", quest.greeting);
        quest.offerText = Field(fx, ref y, fw, "Текст предложения", quest.offerText);
        quest.doneText = Field(fx, ref y, fw, "Текст при сдаче", quest.doneText);

        GUI.Label(new Rect(fx, y + 6f, fw, 44f),
            $"Файл: {QuestDatabase.FilePath}\nТексты видны в игре при разговоре с NPC (E).", _small);

        _scroll = GUILayout.BeginScrollView(_scroll);
        GUILayout.EndScrollView();
    }

    // ----- helpers -----

    private string Field(float x, ref float y, float w, string label, string value)
    {
        GUI.Label(new Rect(x, y + 5f, 170f, 22f), label, _label);
        string result = GUI.TextField(new Rect(x + 175f, y, w - 175f, 24f), value ?? "", _field);
        y += 30f;
        return result;
    }

    private int IntField(float x, ref float y, float w, string label, int value)
    {
        string text = Field(x, ref y, w, label, value.ToString());
        return int.TryParse(text, out int parsed) ? Mathf.Clamp(parsed, 0, 9999) : value;
    }

    private void Row(float x, ref float y, float w, string label, string[] options, ref string value)
    {
        GUI.Label(new Rect(x, y + 5f, 170f, 22f), label, _label);
        float bx = x + 175f;
        float bw = Mathf.Min(110f, (w - 175f) / options.Length - 6f);
        foreach (var option in options)
        {
            bool active = option == value;
            GUI.enabled = !active;
            if (GUI.Button(new Rect(bx, y, bw, 24f), option))
                value = option;
            GUI.enabled = true;
            bx += bw + 6f;
        }
        y += 30f;
    }

    private void EnsureStyles()
    {
        if (_title != null) return;

        _title = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
        _title.normal.textColor = new Color(1f, 0.85f, 0.45f);

        _label = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        _label.normal.textColor = new Color(0.85f, 0.85f, 0.8f);

        _field = new GUIStyle(GUI.skin.textField) { fontSize = 14 };
        _button = new GUIStyle(GUI.skin.button) { fontSize = 14 };

        _small = new GUIStyle(GUI.skin.label) { fontSize = 12 };
        _small.normal.textColor = new Color(0.75f, 0.75f, 0.7f);

        _dim = new GUIStyle();
        _dim.normal.background = MakeTex(new Color(0.07f, 0.06f, 0.05f, 0.96f));
    }

    private static Texture2D MakeTex(Color c)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, c);
        tex.Apply();
        return tex;
    }
}
