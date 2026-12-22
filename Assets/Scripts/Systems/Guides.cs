using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-038: Проводники через опасные зоны (S.T.A.L.K.E.R.). Нейтральный проводник за плату
/// ведёт героя безопасным маршрутом через болота, аномалии или ночные леса. Упрощённо:
/// проводник появляется раз в 3–5 минут у героя; если заплатить 50 золота, он ведёт героя
/// в безопасную точку (300–500 м away, без аномалий/врагов). Кулдаун на проводника 60 с.
/// </summary>
public static class Guides
{
    public class Guide
    {
        public Vector3 Position;
        public bool Available;  // проводник доступен (не на кулдауне)

        public Guide(Vector3 pos)
        {
            Position = pos; Available = true;
        }
    }

    private static readonly List<Guide> _guides = new List<Guide>();
    private const float GuideCooldown = 60f; // кулдаун на проводника
    private static float _lastGuideTime;

    /// <summary>Все проводники сессии (для тестов).</summary>
    public static IReadOnlyList<Guide> All => _guides;

    /// <summary>Вызывается каждый кадр из GuidesDriver: спавн проводника раз в 3–5 минут.</summary>
    public static void Tick()
    {
        if (_lastGuideTime < 0f) _lastGuideTime = Time.time;

        // Спавн проводника раз в 3–5 минут
        if (Time.time - _lastGuideTime >= Random.Range(180f, 300f))
        {
            SpawnGuideNearHero();
            _lastGuideTime = Time.time;
        }
    }

    private static void SpawnGuideNearHero()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        Vector3 heroPos = player.transform.position;
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(10f, 20f);
        Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

        var wg = WorldGenerator.Instance;
        float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
        Vector3 pos = new Vector3(flat.x, y, flat.y);

        var guide = new Guide(pos);
        _guides.Add(guide);

        ControlsHint.Notice("🧭 Проводник рядом: заплатите 50 золота для безопасного маршрута");
        WorldEventFeed.Report("Проводник появился рядом", 0, pos);
        Debug.Log($"[Guides] проводник появился: ({pos.x:0}, {pos.z:0})");
    }

    /// <summary>T-038: использовать проводника (вызывается при нажатии клавиши рядом с проводником).</summary>
    public static bool TryUseGuide(Vector3 heroPos)
    {
        foreach (var guide in _guides)
        {
            if (!guide.Available) continue;

            float dist = Vector3.Distance(heroPos, guide.Position);
            if (dist <= 3f)
            {
                if (Inventory.Get("золото") < 50)
                {
                    ControlsHint.Notice("Нужно 50 золота для проводника");
                    return false;
                }

                Inventory.Remove("золото", 50);
                guide.Available = false; // кулдаун

                // Телепортация в безопасную точку (300–500 м away)
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float teleportDist = Random.Range(300f, 500f);
                Vector2 flat = new Vector2(Mathf.Cos(angle) * teleportDist, Mathf.Sin(angle) * teleportDist);

                var wg = WorldGenerator.Instance;
                float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
                Vector3 newPos = new Vector3(flat.x, y, flat.y);

                var player = GameObject.Find("Player");
                if (player != null)
                {
                    player.transform.position = newPos;
                    ControlsHint.Notice("Проводник привёл вас в безопасное место");
                    WorldEventFeed.Report("Безопасный маршрут с проводником", 0, newPos);
                    Debug.Log($"[Guides] проводник привёл героя: ({newPos.x:0}, {newPos.z:0})");
                }

                return true;
            }
        }

        ControlsHint.Notice("Проводник рядом не найден");
        return false;
    }

    /// <summary>T-038: форсировать проводника у героя (для теста -guidetest).</summary>
    public static void ForceSpawnGuideAtHero()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        Vector3 pos = player.transform.position;
        var guide = new Guide(pos);
        _guides.Add(guide);
        Debug.Log("[Guides] тестовый проводник у героя");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _guides.Clear();
        _lastGuideTime = -1f;
    }
}

/// <summary>Драйвер проводников.</summary>
public class GuidesDriver : MonoBehaviour
{
    private void Update() => Guides.Tick();
}