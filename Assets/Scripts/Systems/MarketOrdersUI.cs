using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-346 (HB15): UI доски заказов города — OnGUI-панель в городе/у торговца: список заказов,
/// требования, награда, срок, кнопки «Взять»/«Сдать», прогресс и метка на карте.
/// Открывается клавишей B рядом с городом (радиус 30 м от центра).
/// </summary>
public class MarketOrdersUI : MonoBehaviour
{
    private bool _open;
    private Vector2 _scrollPos;
    private GUIStyle _titleStyle, _labelStyle, _btnStyle;

    private void Awake()
    {
        EnsureStyles();
    }

    private void EnsureStyles()
    {
        if (_titleStyle != null) return;
        _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
        _titleStyle.normal.textColor = Color.white;
        _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        _labelStyle.normal.textColor = new Color(0.92f, 0.92f, 0.92f);
        _btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 13 };
    }

    private void Update()
    {
        // Клавиша B — открыть/закрыть доску заказов рядом с городом
        if (Input.GetKeyDown(KeyCode.B))
        {
            var player = GameObject.Find("Player");
            if (player == null) return;

            // Найти ближайший город
            string nearestCity = null;
            float bestDist = float.MaxValue;
            foreach (var city in Cities.All)
            {
                float d = Vector3.Distance(player.transform.position, city.Center);
                if (d < bestDist) { bestDist = d; nearestCity = city.Name; }
            }

            if (bestDist <= 30f && nearestCity != null)
            {
                _open = !_open;
                if (_open)
                {
                    // Сгенерировать заказы для города, если ещё нет
                    if (MarketOrders.GetAvailableOrders(nearestCity).Count == 0)
                        MarketOrders.GenerateForCity(nearestCity, Vector3.zero, DayNightCycle.DayCount);
                }
            }
            else
            {
                ControlsHint.Notice("Доска заказов доступна только в городах (радиус 30 м)");
            }
        }
    }

    private void OnGUI()
    {
        if (!_open) return;
        EnsureStyles();

        var player = GameObject.Find("Player");
        if (player == null) { _open = false; return; }

        // Найти ближайший город
        string nearestCity = null;
        float bestDist = float.MaxValue;
        foreach (var city in Cities.All)
        {
            float d = Vector3.Distance(player.transform.position, city.Center);
            if (d < bestDist) { bestDist = d; nearestCity = city.Name; }
        }

        if (bestDist > 30f) { _open = false; return; } // player ушёл из города — закрыть

        float pw = Mathf.Min(620f, Screen.width - 40f);
        float ph = Mathf.Min(Screen.height - 40f, 820f);
        var panel = new Rect(Screen.width * 0.5f - pw * 0.5f, Screen.height * 0.5f - ph * 0.5f, pw, ph);

        var dim = new GUIStyle();
        dim.normal.background = MakeTex(1, 1, new Color(0f, 0f, 0f, 0.78f));
        GUI.Box(panel, "", dim);

        GUI.Label(new Rect(panel.x + 8f, panel.y + 8f, pw - 16f, 28f),
            $"Доска заказов города: {nearestCity}  |  Активных заказов: {MarketOrders.ActiveCount}/3", _titleStyle);

        float scrollTop = panel.y + 42f;
        float scrollH = ph - 42f - 44f;
        float contentW = pw - 42f;
        float x0 = 4f;
        float y = 0f;

        // Доступные заказы города
        var available = MarketOrders.GetAvailableOrders(nearestCity);
        if (available.Count == 0)
        {
            GUI.Label(new Rect(x0 + 8f, y + 4f, contentW - 16f, 26f), "Заказы отсутствуют — приходите завтра", _labelStyle);
            y += 34f;
        }
        else
        {
            foreach (var order in available)
            {
                string deadlineText = $"срок {order.deadline - Time.time:0} с";
                string rewardText = $"награда {order.goldReward} зол. + {order.reputationReward} реп.";
                GUI.Label(new Rect(x0 + 8f, y + 4f, contentW - 200f, 26f),
                    $"{order.item} ×{order.count} для {order.city} ({deadlineText}, {rewardText})", _labelStyle);

                bool canAccept = MarketOrders.ActiveCount < 3;
                GUI.enabled = canAccept;
                if (GUI.Button(new Rect(contentW - 178f, y, 150f, 28f), "Взять", _btnStyle) && canAccept)
                {
                    MarketOrders.AcceptOrder(order.id);
                    // Метка на карте ставится через слухи (T-344), не из OnGUI
                }
                GUI.enabled = true;
                y += 34f;
            }
        }

        // Активные заказы игрока
        y += 8f;
        GUI.Label(new Rect(x0 + 8f, y, contentW - 16f, 24f), "Активные заказы:", _labelStyle);
        y += 26f;

        var active = MarketOrders.GetActiveOrders();
        if (active.Count == 0)
        {
            GUI.Label(new Rect(x0 + 8f, y + 4f, contentW - 16f, 26f), "Нет активных заказов", _labelStyle);
            y += 34f;
        }
        else
        {
            foreach (var order in active)
            {
                float timeLeft = order.deadline - Time.time;
                string deadlineText = timeLeft > 0 ? $"осталось {timeLeft:0} с" : "СРОК ИСТЁК";
                string progressText = $"есть {Inventory.Get(order.item)}/{order.count}";
                GUI.Label(new Rect(x0 + 8f, y + 4f, contentW - 200f, 26f),
                    $"{order.item} ×{order.count} → {order.city} ({deadlineText}, {progressText})", _labelStyle);

                bool canDeliver = timeLeft > 0 && Inventory.Get(order.item) >= order.count;
                GUI.enabled = canDeliver;
                if (GUI.Button(new Rect(contentW - 178f, y, 150f, 28f), "Сдать", _btnStyle) && canDeliver)
                {
                    MarketOrders.DeliverOrder(order.id);
                }
                GUI.enabled = true;
                y += 34f;
            }
        }

        // Закрытие — фиксированная кнопка внизу панели
        if (GUI.Button(new Rect(panel.xMax - 160f, panel.yMax - 40f, 144f, 30f), "Закрыть (B)", _btnStyle))
            _open = false;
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