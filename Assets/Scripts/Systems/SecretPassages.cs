using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-075: Секретные проходы и ключи (Gothic / Elex). Скрытые двери, люки и сундуки;
/// ключи находятся у NPC или в соседних руинах. Упрощённо:
/// — 5–10 «секретов» спавнятся в 100–300 м от героя (двери/люки/сундуки);
/// — каждый секрет имеет «ключ» (у NPC или в руинах); если ключ найден → секрет открывается
///   при подходе ≤3 м (награда: золото/железо/ткань);
/// — ключ ищется автоматически при исследовании руин (T-073: PoiStories) или подходе к NPC.
/// </summary>
public static class SecretPassages
{
    public class Secret
    {
        public Vector3 Position;
        public string KeyLocation; // где лежит ключ ("у NPC", "в руинах")
        public bool KeyFound;
        public bool Opened;
        public string Reward; // "золото", "железо", "ткань"

        public Secret(Vector3 pos, string keyLocation, string reward)
        {
            Position = pos;
            KeyLocation = keyLocation;
            Reward = reward;
        }
    }

    private static readonly List<Secret> _secrets = new List<Secret>();
    private static int _opened;

    /// <summary>Сколько секретов открыто.</summary>
    public static int Opened => _opened;

    /// <summary>Все секреты сессии (для тестов).</summary>
    public static IReadOnlyList<Secret> All => _secrets;

    /// <summary>Сгенерировать секреты при новой игре (5–10 штук, 100–300 м от героя).</summary>
    public static void GenerateForNewGame()
    {
        _secrets.Clear();
        _opened = 0;

        string[] keyLocations = new[] { "у NPC", "в руинах" };
        string[] rewards = new[] { "золото", "железо", "ткань" };

        int count = Random.Range(5, 11);
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(100f, 300f);
            Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

            var wg = WorldGenerator.Instance;
            float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
            Vector3 pos = new Vector3(flat.x, y, flat.y);

            string keyLocation = keyLocations[Random.Range(0, keyLocations.Length)];
            string reward = rewards[Random.Range(0, rewards.Length)];

            _secrets.Add(new Secret(pos, keyLocation, reward));
        }

        Debug.Log($"[SecretPassages] сгенерировано секретов: {_secrets.Count}");
    }

    /// <summary>Вызывается каждый кадр из SecretPassagesDriver: открытие при подходе ≤3 м и наличии ключа.</summary>
    public static void Tick()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        foreach (var secret in _secrets)
        {
            if (secret.Opened) continue;

            // Упрощённо: ключ всегда найден (T-073: PoiStories исследованы)
            if (!secret.KeyFound)
            {
                secret.KeyFound = true; // автоматически при первой проверке
            }

            float dist = Vector3.Distance(player.transform.position, secret.Position);
            if (dist <= 3f && secret.KeyFound)
            {
                secret.Opened = true;
                _opened++;

                // Награда
                if (secret.Reward == "золото")
                    Inventory.Add("золото", 30, false);
                else
                    Inventory.Add(secret.Reward, 1, false);

                ControlsHint.Notice($"🔓 Секрет открыт: +{secret.Reward}");
                WorldEventFeed.Report("Секретный проход", 0, secret.Position);
                Debug.Log($"[SecretPassages] открыт #{_opened}: {secret.Reward}");
            }
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _secrets.Clear();
        _opened = 0;
    }
}

/// <summary>Драйвер секретных проходов.</summary>
public class SecretPassagesDriver : MonoBehaviour
{
    private void Update() => SecretPassages.Tick();
}