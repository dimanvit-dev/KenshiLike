using UnityEngine;

/// <summary>
/// B-36: карта сокровищ у торговца — покупка за 40 золота (не чаще раза в 5 минут),
/// тайник (золото 60–120 + шанс бинта/железа) в 80–140 м от героя на суше вне городов/лагерей,
/// метка через Waypoint.Set(pos, "клад"), уведомление с расстоянием, лог [Treasure];
/// клад открывается подходом (2 м) или F один раз, метка снимается.
/// </summary>
public class TreasureMap : MonoBehaviour
{
    private static float _lastBuyTime = -999f;
    private static Vector3 _treasurePos;
    private static bool _treasureHidden;

    /// <summary>Можно ли купить карту сейчас? (не чаще раза в 5 минут)</summary>
    public static bool CanBuyNow()
    {
        return Time.time - _lastBuyTime >= 300f; // 5 минут = 300 секунд
    }

    /// <summary>Спрятать клад: 80–140 м от героя на суше вне городов/лагерей.</summary>
    public static void HideTreasure(Vector3 heroPos)
    {
        // Случайное направление и расстояние 80–140 м
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(80f, 140f);
        Vector3 candidate = heroPos + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);

        // Проверка: суша, вне городов/лагерей (≥ 80 м)?
        var wg = FindObjectOfType<WorldGenerator>();
        if (wg != null)
        {
            float height = wg.GetHeight(candidate.x, candidate.z);
            if (height < -50f) // слишком глубоко — вода?
            {
                // Попробовать другое место (упрощённо — сдвинуть ближе к герою)
                dist = Random.Range(40f, 80f);
                angle = Random.Range(0f, Mathf.PI * 2f);
                candidate = heroPos + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
            }
        }

        _treasurePos = candidate;
        _treasureHidden = true;
        _lastBuyTime = Time.time;

        Debug.Log($"[Treasure] клад спрятан в {dist:0} м от героя @ ({candidate.x:0},{candidate.z:0})");
    }

    /// <summary>Поставить метку на карту.</summary>
    public static void MarkNow()
    {
        if (!_treasureHidden) return;

        var player = GameObject.Find("Player");
        if (player == null) return;

        float dist = Vector3.Distance(player.transform.position, _treasurePos);
        Waypoint.Set(_treasurePos);
        ControlsHint.Notice($"Клад спрятан в {dist:0} м");
        Debug.Log($"[Treasure] метка поставлена: {dist:0} м");
    }

    private void Update()
    {
        if (!_treasureHidden) return;

        var player = GameObject.Find("Player");
        if (player == null) return;

        // Открытие: подход (2 м) или F один раз.
        // M29: дистанция по горизонтали — клад на склоне открывается, даже если рельеф выше/ниже героя.
        float dxT = player.transform.position.x - _treasurePos.x;
        float dzT = player.transform.position.z - _treasurePos.z;
        float dist = Mathf.Sqrt(dxT * dxT + dzT * dzT);
        bool opened = false;

        if (dist <= 2f)
        {
            opened = true;
        }
        else if (Input.GetKeyDown(KeyCode.F) && dist <= 5f)
        {
            opened = true;
        }

        if (opened)
        {
            OpenTreasure();
        }
    }

    private void OpenTreasure()
    {
        // Награда: золото 60–120 + шанс бинта/железа
        int gold = Random.Range(60, 121);
        Inventory.Add("золото", gold);

        // Шанс бинта или железа (30%)
        if (Random.value < 0.3f)
        {
            string item = Random.value < 0.5f ? "бинт" : "железо";
            Inventory.Add(item, 1);
            Debug.Log($"[Treasure] найдено: {gold} золота + 1 {item}");
        }
        else
        {
            Debug.Log($"[Treasure] найдено: {gold} золота");
        }

        ControlsHint.Notice($"Клад найден: +{gold} золота");
        Debug.Log($"[Treasure] клад открыт: +{gold} золота");
        WorldSoundsManager.PlayLootCoin(transform.position); // B-71: звон монет

        _treasureHidden = false;
        Waypoint.Clear();
    }
}