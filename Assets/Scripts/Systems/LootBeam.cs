using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-383 (HB23): столб света над лутом — процедурный луч/искры над редкими предметами и сундуками
/// с цветом качества, исчезает при подборе/открытии.
/// API: SpawnBeam(pos, quality), RemoveBeam(pos), ActiveBeams(), BeamCount().
/// Интегрируется с LootChest, RuinLoot, CorpseLoot (редкий лут) и ItemQuality (цвет).
/// </summary>
public static class LootBeam
{
    public class Beam
    {
        public Vector3 pos;
        public int quality;
        public GameObject visual;
        public float spawnedAt;
    }

    private static readonly List<Beam> _beams = new List<Beam>();
    private static int _spawnedCount;
    private static int _removedCount;

    /// <summary>Сколько лучей порождено (для самопроверки).&lt;/summary&gt;
    public static int SpawnedCount => _spawnedCount;
    /// <summary>Сколько лучей удалено (для самопроверки).&lt;/summary&gt;
    public static int RemovedCount => _removedCount;

    /// <summary>Активные лучи.&lt;/summary&gt;
    public static List<Beam> ActiveBeams() => new List<Beam>(_beams);
    /// <summary>Количество активных лучей.&lt;/summary&gt;
    public static int BeamCount() => _beams.Count;

    /// <summary>Породить столб света над предметом/сундуком: цвет по качеству (ItemQuality.Colors), высота 3 м, тонкий цилиндр + искры (упрощённо — цветной куб).</summary>
    public static Beam SpawnBeam(Vector3 pos, int quality, bool silent = false)
    {
        quality = Mathf.Clamp(quality, 0, ItemQuality.Max);
        Color color = ItemQuality.ColorOf(quality);

        // Визуал: высокий тонкий куб (столб) с цветом качества, полупрозрачный
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = $"LootBeam_{quality}";
        go.transform.position = pos + Vector3.up * 1.5f;
        go.transform.localScale = new Vector3(0.3f, 1.5f, 0.3f);

        var renderer = go.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material.color = color;
            // Полупрозрачность через alpha (упрощённо — color.a)
            Color c = renderer.material.color;
            c.a = 0.6f;
            renderer.material.color = c;
        }

        // Отключить коллайдер (луч — не препятствие)
        var collider = go.GetComponent<Collider>();
        if (collider != null) Object.Destroy(collider);

        var beam = new Beam { pos = pos, quality = quality, visual = go, spawnedAt = Time.time };
        _beams.Add(beam);
        _spawnedCount++;

        if (!silent) Debug.Log($"[LootBeam] столб света (качество {ItemQuality.Name(quality)}) порождён в {pos}");
        return beam;
    }

    /// <summary>Удалить столб света в позиции (при подборе/открытии): радиус 1 м.</summary>
    public static void RemoveBeam(Vector3 pos, bool silent = false)
    {
        for (int i = _beams.Count - 1; i >= 0; i--)
        {
            var beam = _beams[i];
            float dist = Vector3.Distance(beam.pos, pos);
            if (dist <= 1f)
            {
                if (beam.visual != null) Object.Destroy(beam.visual);
                _beams.RemoveAt(i);
                _removedCount++;
                if (!silent) Debug.Log($"[LootBeam] столб света удалён в {pos}");
                return; // удаляем только один (ближайший)
            }
        }
    }

    /// <summary>Тик: вращение лучей вокруг оси Y (для визуального эффекта).</summary>
    public static void TickBeams(float deltaTime)
    {
        foreach (var beam in _beams)
        {
            if (beam.visual != null)
                beam.visual.transform.Rotate(Vector3.up, 90f * deltaTime); // 90°/сек
        }
    }

    /// <summary>Сброс при новой игре.&lt;/summary&gt;
    public static void ResetForNewGame()
    {
        foreach (var b in _beams)
            if (b.visual != null) Object.Destroy(b.visual);
        _beams.Clear();
        _spawnedCount = 0;
        _removedCount = 0;
        Debug.Log("[LootBeam] сброшено при новой игре");
    }
}