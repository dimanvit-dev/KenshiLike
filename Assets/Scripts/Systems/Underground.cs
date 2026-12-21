using UnityEngine;

/// <summary>
/// T-031: Многоуровневые подземелья (Dwarf Fortress). Руины с лестницами вниз, этажами,
/// ловушками и сокровищами: чем глубже, тем опаснее. Упрощённо: один уровень под землёй
/// (яма/пещера, −10 м от поверхности) с сундуком и ловушкой. Лестница спуска/подъёма.
/// Ловушка — урон при входе (10 HP). Сундук — лут (золото 50–100 + железо 2–4).
/// </summary>
public static class Underground
{
    private const float Depth = -10f; // глубина подземелья относительно поверхности

    /// <summary>Заспавнить подземелье в точке (вызывается из WorldGenerator при генерации руин).</summary>
    public static void SpawnDungeon(Vector3 surfacePos)
    {
        // Глубина: surfacePos.y + Depth
        Vector3 underPos = new Vector3(surfacePos.x, surfacePos.y + Depth, surfacePos.z);

        // Лестница вниз (визуал: cylinder + текст «вниз»)
        var stairsGo = new GameObject("UndergroundStairs");
        stairsGo.transform.position = surfacePos;
        var stairs = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stairs.transform.SetParent(stairsGo.transform);
        stairs.transform.localPosition = Vector3.up * 0.5f;
        stairs.transform.localScale = new Vector3(1.5f, 1f, 1.5f);
        stairs.GetComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateMaterial(new Color(0.6f, 0.5f, 0.4f));

        // Лестница вверх (в подземелье)
        var upStairsGo = new GameObject("UndergroundUpStairs");
        upStairsGo.transform.position = underPos;
        var upStairs = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        upStairs.transform.SetParent(upStairsGo.transform);
        upStairs.transform.localPosition = Vector3.up * 0.5f;
        upStairs.transform.localScale = new Vector3(1.5f, 1f, 1.5f);
        upStairs.GetComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateMaterial(new Color(0.5f, 0.4f, 0.3f));

        // Ловушка (сpike trap): при входе в радиус 2 м от центра подземелья — 10 HP урона
        var trapGo = new GameObject("UndergroundTrap");
        trapGo.transform.position = underPos;
        trapGo.AddComponent<TrapTrigger>();

        // Сундук с лутом
        var chestGo = new GameObject("UndergroundChest");
        chestGo.transform.position = underPos + new Vector3(3f, 0f, 0f);
        chestGo.AddComponent<ChestLoot>();

        Debug.Log($"[Underground] подземелье заспавнено на глубине {Depth:0} м @ ({surfacePos.x:0},{surfacePos.z:0})");
        WorldEventFeed.Report("Обнаружено подземелье в руинах", 0, surfacePos);
    }

    /// <summary>Сброс при новой игре (статических данных нет — заглушка).</summary>
    public static void ResetForNewGame() { }
}

/// <summary>Ловушка в подземелье: при входе героя в 2 м — 10 HP урона (один раз).</summary>
public class TrapTrigger : MonoBehaviour
{
    private bool _triggered;

    private void Update()
    {
        if (_triggered) return;

        var player = GameObject.Find("Player");
        if (player == null) return;

        float dist = Vector3.Distance(transform.position, player.transform.position);
        if (dist <= 2f)
        {
            _triggered = true;
            // Урон герою: 10 HP
            var combat = player.GetComponent<SwordCombat>();
            if (combat != null)
            {
                combat.TakeDamage(10f);
                Debug.Log("[TrapTrigger] ловушка сработала: 10 HP урона");
                ControlsHint.Notice("Ловушка! −10 HP");
                WorldEventFeed.Report("Ловушка в подземелье сработала", 1);
            }
            Destroy(gameObject); // ловушка срабатывает один раз
        }
    }
}

/// <summary>Сундук с лутом в подземелье: при подборе (≤2 м) — золото 50–100 + железо 2–4.</summary>
public class ChestLoot : MonoBehaviour
{
    private void Update()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        float dist = Vector3.Distance(transform.position, player.transform.position);
        if (dist <= 2f)
        {
            // Лут: золото 50–100 + железо 2–4
            int gold = Random.Range(50, 101);
            int iron = Random.Range(2, 5);
            Inventory.Add("золото", gold);
            Inventory.Add("железо", iron);

            ControlsHint.Notice($"Сундук: +{gold} золота, +{iron} железа");
            WorldEventFeed.Report($"Сундук в подземелье открыт: +{gold} золота", 0);
            Debug.Log($"[ChestLoot] сундук открыт: золото {gold}, железо {iron}");
            Destroy(gameObject);
        }
    }
}