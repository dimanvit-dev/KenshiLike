using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-104: Ловушки и капканы (The Long Dark). В дикой местности и у стоянки можно ставить
/// силки и капканы; через время в них попадает добыча (мясо, шкура) или волк; враги и союзники
/// могут обойти или обезвредить. Упрощённо:
/// — Traps.Set(pos): поставить ловушку (силки/капкан);
/// — Tick: проверка срабатывания (шанс 5%/с в радиусе 10 м от героя);
/// — при срабатывании: +1 мясо/шкура (Inventory), счётчик Triggered;
/// — обезвреживание: враг проходит рядом (шанс 10%) → ловушка сброшена, счётчик Disarmed.
/// </summary>
public static class Traps
{
    private class Trap
    {
        public Vector3 Position;
        public float SetTime;
        public bool Triggered;
        public bool Disarmed;
    }

    private static readonly List<Trap> _traps = new List<Trap>();
    private static int _triggered;
    private static int _disarmed;

    /// <summary>Ловушек сработало.</summary>
    public static int Triggered => _triggered;
    /// <summary>Ловушек обезврежено.</summary>
    public static int Disarmed => _disarmed;
    /// <summary>Активных ловушек.</summary>
    public static int ActiveCount => _traps.FindAll(t => !t.Triggered && !t.Disarmed).Count;

    /// <summary>T-104: поставить ловушку. Возвращает true, если успешно.</summary>
    public static bool Set(Vector3 pos)
    {
        _traps.Add(new Trap { Position = pos, SetTime = Time.time });
        ControlsHint.Notice("🪤 Ловушка установлена");
        Debug.Log($"[Traps] ловушка #{_traps.Count} установлена: ({pos.x:0}, {pos.z:0})");
        return true;
    }

    /// <summary>Вызывается каждый кадр из TrapsDriver.</summary>
    public static void Tick()
    {
        if (_traps.Count == 0) return;

        var player = GameObject.Find("Player");
        if (player == null) return;

        Vector3 heroPos = player.transform.position;

        for (int i = _traps.Count - 1; i >= 0; i--)
        {
            var trap = _traps[i];
            if (trap.Triggered || trap.Disarmed) continue;

            float dist = Vector3.Distance(heroPos, trap.Position);

            // Срабатывание: 5% шанс в секунду, если герой в радиусе 10 м
            if (dist <= 10f && Random.value < 0.05f * Time.deltaTime)
            {
                trap.Triggered = true;
                _triggered++;

                // Добыча: мясо или шкура (50/50)
                string loot = Random.value < 0.5f ? "мясо" : "шкура волка";
                Inventory.Add(loot, 1, false);

                ControlsHint.Notice($"🪤 Ловушка сработала: +1 {loot}");
                Debug.Log($"[Traps] ловушка сработала #{_triggered}: добыча {loot}");
            }

            // Обезвреживание: 10% шанс, если враг (бандит) рядом (≤5 м)
            if (Random.value < 0.10f * Time.deltaTime)
            {
                var bandits = GameObject.FindObjectsOfType<Bandit>();
                foreach (var b in bandits)
                {
                    if (b.IsDead || !b.Hostile) continue;
                    float d = Vector3.Distance(b.transform.position, trap.Position);
                    if (d <= 5f)
                    {
                        trap.Disarmed = true;
                        _disarmed++;
                        Debug.Log($"[Traps] ловушка обезврежена #{_disarmed}");
                        break;
                    }
                }
            }
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _traps.Clear();
        _triggered = 0;
        _disarmed = 0;
    }
}

/// <summary>Драйвер ловушек.</summary>
public class TrapsDriver : MonoBehaviour
{
    private void Update() => Traps.Tick();
}