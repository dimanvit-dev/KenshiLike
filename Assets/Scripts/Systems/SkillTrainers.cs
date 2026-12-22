using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-072: Учителя навыков (Gothic / Elex). NPC-наставники обучают приёмам (парирование,
/// сильный удар, скрытность, лечение) за золото и репутацию. Упрощённо:
/// — 4 учителя (парирование, сильный удар, скрытность, лечение) спавнятся в 50–200 м от героя;
/// — каждый учитель доступен раз в 5 минут; обучение стоит 50 золота и +1 репутации его фракции;
/// — после обучения: навык повышается (Stats.AddLevel или прямой баф).
/// </summary>
public static class SkillTrainers
{
    public class Trainer
    {
        public string Skill; // "парирование", "сильный удар", "скрытность", "лечение"
        public Vector3 Position;
        public float LastTrainTime; // время последнего обучения (-1 — никогда)

        public Trainer(string skill, Vector3 pos)
        {
            Skill = skill;
            Position = pos;
            LastTrainTime = -1f;
        }
    }

    private static readonly List<Trainer> _trainers = new List<Trainer>();
    private static int _trained;

    /// <summary>Сколько обучений произошло.</summary>
    public static int Trained => _trained;

    /// <summary>Все учителя сессии (для тестов).</summary>
    public static IReadOnlyList<Trainer> All => _trainers;

    /// <summary>Сгенерировать учителей при новой игре (4 штуки, 50–200 м от героя).</summary>
    public static void GenerateForNewGame()
    {
        _trainers.Clear();
        _trained = 0;

        string[] skills = new[] { "парирование", "сильный удар", "скрытность", "лечение" };

        for (int i = 0; i < skills.Length; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(50f, 200f);
            Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

            var wg = WorldGenerator.Instance;
            float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
            Vector3 pos = new Vector3(flat.x, y, flat.y);

            _trainers.Add(new Trainer(skills[i], pos));
        }

        Debug.Log($"[SkillTrainers] сгенерировано учителей: {_trainers.Count}");
    }

    /// <summary>Вызывается каждый кадр из SkillTrainersDriver: обучение при подходе ≤3 м и наличии золота.</summary>
    public static void Tick()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        foreach (var trainer in _trainers)
        {
            // Кулдаун 5 минут на учителя
            if (trainer.LastTrainTime >= 0f && Time.time - trainer.LastTrainTime < 300f) continue;

            float dist = Vector3.Distance(player.transform.position, trainer.Position);
            if (dist > 3f) continue;

            // Обучение: 50 золота + +1 репутации Нейтралов
            if (Inventory.Get("золото") >= 50)
            {
                Inventory.Remove("золото", 50);
                Reputation.Add(Faction.Neutral, 1);
                trainer.LastTrainTime = Time.time;
                _trained++;

                // Упрощённо: начислим опыт стата в зависимости от навыка
                string skill = trainer.Skill;
                if (skill == "парирование" || skill == "сильный удар")
                    Stats.AddXp(Stats.Kind.Strength, 50f); // упрощённо: сила для обоих
                else if (skill == "скрытность")
                    Stats.AddXp(Stats.Kind.Dexterity, 50f);
                else if (skill == "лечение")
                    Stats.AddXp(Stats.Kind.Toughness, 50f);

                ControlsHint.Notice($"📚 Обучение: {skill} — −50 золота, +1 репутации, навык повышен");
                WorldEventFeed.Report($"Обучение: {skill}", 0, trainer.Position);
                Debug.Log($"[SkillTrainers] обучение #{_trained}: {skill}");
            }
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _trainers.Clear();
        _trained = 0;
    }
}

/// <summary>Драйвер учителей навыков.</summary>
public class SkillTrainersDriver : MonoBehaviour
{
    private void Update() => SkillTrainers.Tick();
}