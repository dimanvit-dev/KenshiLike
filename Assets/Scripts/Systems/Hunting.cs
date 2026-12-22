using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-087: Охота и разделка добычи (Red Dead Redemption 2). Качество шкуры и мяса зависит
/// от оружия и способа охоты; туши можно перевозить и разделывать у станка. Упрощённо:
/// — у героя есть «мешок туш» (List<Corpse>): каждая туша — тип зверя (волк/олень/кабан)
///   и качество (отличное/хорошее/среднее/плохое);
/// — качество зависит от оружия (огнестрельное → плохое, клинковое → хорошее, лучники → среднее);
/// — разделка у станка (T-088: Workshop или отдельная точка): туша → шкура + мясо (кол-во
///   зависит от качества: отличное → 2 шкуры + 3 мяса, плохое → 1 шкура + 1 мясо);
/// — счётчики разделок — для экономики/крафта.
/// </summary>
public static class Hunting
{
    public class Corpse
    {
        public string Animal;     // "волк", "олень", "кабан"
        public string Quality;    // "отличное", "хорошее", "среднее", "плохое"
        public bool Processed;

        public Corpse(string animal, string quality)
        {
            Animal = animal;
            Quality = quality;
        }
    }

    private static readonly List<Corpse> _corpses = new List<Corpse>();
    private static int _processed;
    private static int _hides;
    private static int _meat;

    /// <summary>Сколько туш разделано.</summary>
    public static int Processed => _processed;
    /// <summary>Сколько шкур получено.</summary>
    public static int Hides => _hides;
    /// <summary>Сколько мяса получено.</summary>
    public static int Meat => _meat;
    /// <summary>Все туши сессии (для тестов).</summary>
    public static IReadOnlyList<Corpse> All => _corpses;

    /// <summary>
    /// T-087: зверь убит — добавить тушу в мешок. Качество зависит от оружия.
    /// Упрощённо: оружие определяется по Level героя (высокий уровень → клинковое → хорошее).
    /// </summary>
    public static void NoteKill(string animal, int heroLevel)
    {
        string quality;
        if (heroLevel >= 7) quality = "хорошее";      // клинковое оружие (высокий уровень)
        else if (heroLevel >= 4) quality = "среднее"; // обычное
        else quality = "плохое";                        // слабое оружие

        _corpses.Add(new Corpse(animal, quality));
        Debug.Log($"[Hunting] туша: {animal}, качество={quality}");
    }

    /// <summary>
    /// T-087: разделка туши у станка — качество → шкуры + мясо.
    /// Упрощённо: разделывается первая неразделанная туша.
    /// </summary>
    public static bool ProcessNext()
    {
        foreach (var corpse in _corpses)
        {
            if (corpse.Processed) continue;

            corpse.Processed = true;
            _processed++;

            int hidesCount, meatCount;
            switch (corpse.Quality)
            {
                case "отличное": hidesCount = 2; meatCount = 3; break;
                case "хорошее": hidesCount = 1; meatCount = 2; break;
                case "среднее": hidesCount = 1; meatCount = 1; break;
                default: hidesCount = 1; meatCount = 1; break; // "плохое"
            }

            _hides += hidesCount;
            _meat += meatCount;

            // Упрощённо: добавляем в инвентарь как «шкура» и «мясо» (если такие предметы есть)
            // (проверяем, есть ли такие предметы в Inventory — если нет, просто счётчики)
            Debug.Log($"[Hunting] разделано: {corpse.Animal} ({corpse.Quality}) → +{hidesCount} шкур, +{meatCount} мяса");
            return true;
        }
        return false;
    }

    /// <summary>T-087: форсировать убийство зверя (для теста -hunttest).</summary>
    public static void ForceKill(string animal, int heroLevel) => NoteKill(animal, heroLevel);

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _corpses.Clear();
        _processed = 0;
        _hides = 0;
        _meat = 0;
    }
}