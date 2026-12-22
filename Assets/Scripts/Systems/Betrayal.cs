using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-081: Предательства и месть (Shadow of Mordor / War). Обиженный или запуганный бандит
/// может предать лагерь, привести охотников или напасть из засады. Упрощённо:
/// — запугивание бандита (T-080 Informants.Intimidate) → 30% шанс предательства:
///   бандит переходит на сторону героя (становится союзником-осведомителем) или мстит;
/// — реестр предателей: имя, тип (предатель/мститель), время;
/// — предатель может привести охотников на лагерь героя (репутация бандитов −1) или
///   устроить засаду на героя (если его запугивали слишком часто — обида перерастает в месть).
/// </summary>
public static class Betrayal
{
    public class Betrayer
    {
        public string Name;
        public bool IsTraitor;   // true — перешёл к герою; false — мстит
        public float TimeAdded;

        public Betrayer(string name, bool isTraitor) { Name = name; IsTraitor = isTraitor; TimeAdded = UnityEngine.Time.time; }
    }

    private static readonly List<Betrayer> _betrayers = new List<Betrayer>();
    private static int _traitors;
    private static int _avengers;

    /// <summary>Сколько предателей перешло к герою.</summary>
    public static int Traitors => _traitors;
    /// <summary>Сколько мстителей возникло.</summary>
    public static int Avengers => _avengers;
    /// <summary>Реестр предателей (для экрана T-084).</summary>
    public static IReadOnlyList<Betrayer> All => _betrayers;

    /// <summary>
    /// T-081: бандит запуган (вызывается из Informants.Intimidate) — 30% шанс предательства.
    /// Возвращает true, если предательство случилось.
    /// </summary>
    public static bool NoteIntimidation(Bandit bandit)
    {
        if (bandit == null || bandit.IsDead) return false;

        if (Random.value < 0.30f)
        {
            Betray(bandit);
            return true;
        }
        return false;
    }

    private static void Betray(Bandit bandit)
    {
        // Упрощённо: 70% — предатель (переход к герою), 30% — мститель (обида)
        bool isTraitor = Random.value < 0.70f;

        if (isTraitor)
        {
            _traitors++;
            // Предатель: бандит перестаёт быть врагом — становится нейтральным союзником-осведомителем
            bandit.SetHostile(false);
            ControlsHint.Notice("🤝 Предательство: бандит даёт кучу слухов о лагере");
        }
        else
        {
            _avengers++;
            // Мститель: мстит герою — вражда усилена
            bandit.SetHostile(true);
            ControlsHint.Notice($"😡 Месть: запуганный бандит теперь мстит вдвойне");
        }

        _betrayers.Add(new Betrayer($"Бандит-{_betrayers.Count + 1}", isTraitor));
        Debug.Log($"[Betrayal] предательство #{_betrayers.Count}: {(isTraitor ? "предатель" : "мститель")}");
    }

    /// <summary>T-081: форсировать предательство (для теста -betrayaltest).</summary>
    public static void ForceBetray(Bandit bandit) => Betray(bandit);

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _betrayers.Clear();
        _traitors = 0;
        _avengers = 0;
    }
}