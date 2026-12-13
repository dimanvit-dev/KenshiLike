using UnityEngine;

/// <summary>
/// Полоса здоровья босса: когда игрок рядом со Стражем руин (40 м), сверху экрана
/// появляется широкая полоса с именем, уровнем и HP. Поиск босса — раз в полсекунды,
/// рисуется в OnGUI поверх HUD, но под меню и экраном окончания.
/// </summary>
public class BossBar : MonoBehaviour
{
    private Robot _boss;
    private float _scanTimer;
    private float _shown;          // сглаженная доля HP, чтобы полоса не дёргалась
    private GUIStyle _nameStyle, _hpStyle;
    private Texture2D _white;

    private void Awake()
    {
        _white = new Texture2D(1, 1);
        _white.SetPixel(0, 0, Color.white);
        _white.Apply();
    }

    private void Update()
    {
        _scanTimer -= Time.deltaTime;
        if (_scanTimer > 0f) return;
        _scanTimer = 0.5f;

        var player = GameObject.Find("Player");
        Vector3 p = player != null ? player.transform.position : transform.position;

        _boss = null;
        foreach (var robot in FindObjectsOfType<Robot>())
        {
            if (!robot.IsBoss || robot.IsDead) continue;
            if ((robot.transform.position - p).sqrMagnitude > 40f * 40f) continue;
            _boss = robot;
            break;
        }
    }

    private void OnGUI()
    {
        if (_boss == null || _boss.IsDead) return;
        if (MainMenu.IsOpen || ControlsHint.IsGameOver) return;

        if (_nameStyle == null)
        {
            _nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter };
            _nameStyle.normal.textColor = new Color(1f, 0.82f, 0.45f);

            _hpStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, alignment = TextAnchor.MiddleCenter };
            _hpStyle.normal.textColor = new Color(0.95f, 0.9f, 0.8f);
        }

        float hp = _boss.Health;
        float max = Mathf.Max(1f, _boss.MaxHealth);
        float ratio = Mathf.Clamp01(hp / max);
        _shown = Mathf.MoveTowards(_shown, ratio, Time.deltaTime * 2.5f);

        float w = Mathf.Min(520f, Screen.width - 80f);
        float x = (Screen.width - w) * 0.5f;
        float y = 118f;          // ниже строки HUD и всплывающих уведомлений
        float barH = 16f;

        GUI.color = new Color(0.05f, 0.04f, 0.04f, 0.85f);
        GUI.DrawTexture(new Rect(x - 3f, y - 3f, w + 6f, barH + 6f), _white);

        GUI.color = new Color(0.62f, 0.10f, 0.08f, 0.95f);
        GUI.DrawTexture(new Rect(x, y, w * _shown, barH), _white);

        GUI.color = new Color(1f, 0.55f, 0.3f, 0.9f);
        GUI.DrawTexture(new Rect(x, y, w * _shown, 2f), _white);

        GUI.color = Color.white;
        GUI.Label(new Rect(x, y - 21f, w, 18f), $"Страж руин — уровень {_boss.Level}", _nameStyle);
        GUI.Label(new Rect(x, y + 1f, w, barH), $"{Mathf.CeilToInt(hp)} / {Mathf.CeilToInt(max)}", _hpStyle);
    }
}
