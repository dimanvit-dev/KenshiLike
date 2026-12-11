using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Всплывающие числа урона: мировой объект цели проецируется в экран, текст поднимается
/// и растворяется. Слой чисто визуальный — урон считается в SwordCombat, здесь только
/// обратная связь: сколько сняли и был ли удар критическим.
/// </summary>
public class DamagePopup : MonoBehaviour
{
    private struct Entry
    {
        public Vector3 World;
        public string Text;
        public Color Color;
        public float Born;
    }

    private static readonly List<Entry> _entries = new List<Entry>();
    private static DamagePopup _instance;

    private GUIStyle _style;

    /// <summary>Показать число урона над точкой.</summary>
    public static void Show(Vector3 worldPoint, float amount, bool crit = false)
    {
        Ensure();
        _entries.Add(new Entry
        {
            World = worldPoint + Vector3.up * 1.4f + Random.insideUnitSphere * 0.15f,
            Text = Mathf.RoundToInt(amount) + (crit ? "!" : ""),
            Color = crit ? new Color(1f, 0.85f, 0.25f) : new Color(1f, 0.35f, 0.28f),
            Born = Time.time
        });
        if (_entries.Count > 40) _entries.RemoveRange(0, _entries.Count - 40);
    }

    private static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("DamagePopup");
        _instance = go.AddComponent<DamagePopup>();
    }

    private void LateUpdate()
    {
        for (int i = _entries.Count - 1; i >= 0; i--)
            if (Time.time - _entries[i].Born > 1.1f) _entries.RemoveAt(i);
    }

    private void OnGUI()
    {
        var cam = Camera.main;
        if (cam == null || _entries.Count == 0) return;

        if (_style == null)
        {
            _style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }

        foreach (var e in _entries)
        {
            float age = Time.time - e.Born;
            float t = Mathf.Clamp01(age / 1.1f);

            Vector3 screen = cam.WorldToScreenPoint(e.World + Vector3.up * (0.9f * t));
            if (screen.z < 0.5f) continue; // за камерой

            var color = e.Color;
            color.a = 1f - t;
            _style.normal.textColor = color;

            float y = Screen.height - screen.y;
            GUI.Label(new Rect(screen.x - 60f, y - 12f, 120f, 24f), e.Text, _style);
        }
    }
}
