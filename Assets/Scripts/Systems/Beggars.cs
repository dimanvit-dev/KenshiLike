using UnityEngine;

/// <summary>
/// T-023: просители и беженцы (RimWorld). Два типа случайных NPC:
/// • Проситель — раз в 4–7 минут появляется в 20–30 м от героя и просит еду (сушёное мясо/хлеб)
///   или лекарство (бинт). F рядом (≤5 м): отдал — +2 репутации Нейтралов, с шансом 50%
///   получает подарок 10–25 золота. Игнор 120 с — уходит с обидой (−1 репутации). Убийство — −5.
/// • Беженец — раз в 9–14 минут просит защиту: F рядом — беженец идёт за героем (эскорт).
///   Доставка к ближайшему лагерю (≤15 м от центра) — награда 40 золота, +3 репутации.
///   Игнор 90 с — беженец уходит сам (−1 репутации). Гибель эскорта — −5 репутации.
/// </summary>
public static class Beggars
{
    private const float BeggarMinInterval = 240f, BeggarMaxInterval = 420f;
    private const float RefugeeMinInterval = 540f, RefugeeMaxInterval = 840f;
    private const float BeggarPatience = 120f;   // сколько ждёт проситель помощи
    private const float RefugeePatience = 90f;   // сколько ждёт беженец согласия на эскорт
    private const float InteractDist = 5f;       //.distance для F

    private static float _nextBeggar, _nextRefugee;
    private static Bandit _beggar;
    private static float _beggarSpawnedAt = -1f;
    private static Bandit _refugee;
    private static float _refugeeSpawnedAt = -1f;
    private static bool _escorting;               // беженец идёт за героем
    private static bool _beggarHelped, _refugeeHelped;

    public static bool BeggarActive => _beggar != null && !_beggar.IsDead;
    public static bool RefugeeActive => _refugee != null && !_refugee.IsDead;
    public static bool EscortActive => _escorting && RefugeeActive;

    /// <summary>Вызывается каждый кадр из BeggarsDriver.</summary>
    public static void Tick()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;
        Vector3 heroPos = player.transform.position;

        // --- Проситель: спавн и таймаут ---
        if (_beggar == null || _beggar.IsDead)
        {
            if (_beggar != null && _beggar.IsDead && !_beggarHelped)
            {
                // просителя убили — предательство
                Reputation.Add(Faction.Neutral, -5);
                ControlsHint.Notice("Ты убил просителя! Нейтралы в шоке (−5 репутации)");
                StoryTeller.ReportNews("Убит проситель: нейтралы запомнили предательство");
            }
            _beggar = null; _beggarHelped = false; _beggarSpawnedAt = -1f;

            if (_nextBeggar < 0f) _nextBeggar = Time.time + Random.Range(BeggarMinInterval, BeggarMaxInterval);
            if (Time.time >= _nextBeggar)
            {
                SpawnBeggar(heroPos);
                _nextBeggar = Time.time + Random.Range(BeggarMinInterval, BeggarMaxInterval);
            }
        }
        else
        {
            // проситель рядом с героем: обновляем «дом» (идёт к герою)
            _beggar.SetHome(heroPos, 0f);
            float dist = Vector3.Distance(_beggar.transform.position, heroPos);
            if (dist <= InteractDist && Input.GetKeyDown(KeyCode.F))
                HelpBeggar();
            // таймаут ожидания
            if (_beggarSpawnedAt < 0f) _beggarSpawnedAt = Time.time;
            if (Time.time - _beggarSpawnedAt >= BeggarPatience && !_beggarHelped)
            {
                ControlsHint.Notice("Проситель ушёл ни с чем (−1 репутации)");
                Reputation.Add(Faction.Neutral, -1);
                _beggarHelped = true; // помечаем как «ушёл сам», без штрафа за убийство
                Object.Destroy(_beggar.gameObject);
                _beggar = null; _beggarSpawnedAt = -1f;
            }
        }

        // --- Беженец: спавн, эскорт, таймаут ---
        if (_refugee == null || _refugee.IsDead)
        {
            if (_refugee != null && _refugee.IsDead && !_refugeeHelped)
            {
                // беженца убили во время эскорта — предательство
                Reputation.Add(Faction.Neutral, -5);
                ControlsHint.Notice("Ты убил беженца! Нейтралы в шоке (−5 репутации)");
                StoryTeller.ReportNews("Убит беженец: нейтралы запомнили измену");
                _escorting = false;
            }
            _refugee = null; _refugeeHelped = false; _refugeeSpawnedAt = -1f; _escorting = false;

            if (_nextRefugee < 0f) _nextRefugee = Time.time + Random.Range(RefugeeMinInterval, RefugeeMaxInterval);
            if (Time.time >= _nextRefugee)
            {
                SpawnRefugee(heroPos);
                _nextRefugee = Time.time + Random.Range(RefugeeMinInterval, RefugeeMaxInterval);
            }
        }
        else
        {
            _refugee.SetHome(heroPos, 0f);
            float dist = Vector3.Distance(_refugee.transform.position, heroPos);
            if (!_escorting && dist <= InteractDist && Input.GetKeyDown(KeyCode.F))
            {
                _escorting = true;
                ControlsHint.Notice("Беженец идёт за тобой — доставь его в лагерь");
                StoryTeller.ReportNews("Беженец просит защиты: веди его в ближайший лагерь");
            }

            if (_escorting)
            {
                // успех: беженец у ближайшего лагеря (≤15 м от центра)
                BanditCamp.CampInfo nearest = default;
                float bestDist = float.MaxValue;
                foreach (var camp in BanditCamp.Camps)
                {
                    float d = Vector3.Distance(_refugee.transform.position, camp.center);
                    if (d < bestDist) { bestDist = d; nearest = camp; }
                }
                if (bestDist <= 15f)
                {
                    Inventory.Add("золото", 40);
                    Reputation.Add(Faction.Neutral, 3);
                    ControlsHint.Notice("Беженец достиг лагеря: +40 золота, +3 репутации");
                    StoryTeller.ReportNews("Беженец спасён: нейтралы благодарят (+3 репутации)");
                    _refugeeHelped = true;
                    Object.Destroy(_refugee.gameObject);
                    _refugee = null; _escorting = false; _refugeeSpawnedAt = -1f;
                }
            }
            else
            {
                // таймаут: беженец ждал согласия слишком долго
                if (_refugeeSpawnedAt < 0f) _refugeeSpawnedAt = Time.time;
                if (Time.time - _refugeeSpawnedAt >= RefugeePatience)
                {
                    ControlsHint.Notice("Беженец ушёл ни с чем (−1 репутации)");
                    Reputation.Add(Faction.Neutral, -1);
                    _refugeeHelped = true;
                    Object.Destroy(_refugee.gameObject);
                    _refugee = null; _refugeeSpawnedAt = -1f; _escorting = false;
                }
            }
        }
    }

    private static void SpawnBeggar(Vector3 heroPos)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(20f, 30f);
        Vector3 pos = heroPos + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
        var go = new GameObject("Beggar");
        go.transform.position = pos;
        Bandit.ForceNextFaction(Faction.Neutral);
        Bandit.ForceNextLevel(1);
        var beggar = go.AddComponent<Bandit>();
        beggar.SetHostile(false);
        beggar.SetWild(true);
        beggar.SetHome(heroPos, 0f);
        _beggar = beggar;
        _beggarSpawnedAt = Time.time;
        _beggarHelped = false;
        ControlsHint.Notice("Проситель просит еду или лекарство (F — помочь)");
        Debug.Log($"[Beggars] проситель появился в {dist:0} м");
    }

    private static void SpawnRefugee(Vector3 heroPos)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(25f, 35f);
        Vector3 pos = heroPos + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
        var go = new GameObject("Refugee");
        go.transform.position = pos;
        Bandit.ForceNextFaction(Faction.Neutral);
        Bandit.ForceNextLevel(2);
        var refugee = go.AddComponent<Bandit>();
        refugee.SetHostile(false);
        refugee.SetWild(true);
        refugee.SetHome(heroPos, 0f);
        _refugee = refugee;
        _refugeeSpawnedAt = Time.time;
        _refugeeHelped = false;
        _escorting = false;
        ControlsHint.Notice("Беженец просит защиту: F — согласиться сопроводить в лагерь");
        Debug.Log($"[Beggars] беженец появился в {dist:0} м");
    }

    /// <summary>F рядом с просителем: отдать еду/лекарство.</summary>
    public static void HelpBeggar()
    {
        if (!BeggarActive) return;
        int gold = Inventory.Get("золото");
        bool hasFood = Inventory.Get("сушёное мясо") > 0 || Inventory.Get("хлеб") > 0;
        bool hasBandage = Inventory.Get("бинт") > 0;

        if (hasFood)
        {
            // отдаём еду (preferably мясо)
            if (Inventory.Get("сушёное мясо") > 0) Inventory.Remove("сушёное мясо", 1);
            else Inventory.Remove("хлеб", 1);
            ControlsHint.Notice("Проситель благодарит за еду: +2 репутации");
        }
        else if (hasBandage)
        {
            Inventory.Remove("бинт", 1);
            ControlsHint.Notice("Проситель благодарит за лекарство: +2 репутации");
        }
        else
        {
            ControlsHint.Notice("Нужна еда (сушёное мясо/хлеб) или бинт");
            return;
        }

        Reputation.Add(Faction.Neutral, 2);
        _beggarHelped = true;

        // 50% шанс подарка
        if (Random.value < 0.5f)
        {
            int gift = Random.Range(10, 26);
            Inventory.Add("золото", gift);
            ControlsHint.Notice($"Проситель щедро одарил: +{gift} золота");
        }

        Object.Destroy(_beggar.gameObject);
        _beggar = null; _beggarSpawnedAt = -1f;
    }

    // --- Публичные хуки для теста -beggartest ---
    public static void ForceSpawnBeggar() => SpawnBeggar(GameObject.Find("Player").transform.position);
    public static void ForceSpawnRefugee() => SpawnRefugee(GameObject.Find("Player").transform.position);
    public static void DebugHelpBeggar() => HelpBeggar();

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        if (_beggar != null) { Object.Destroy(_beggar.gameObject); _beggar = null; }
        if (_refugee != null) { Object.Destroy(_refugee.gameObject); _refugee = null; }
        _nextBeggar = _nextRefugee = -1f;
        _beggarHelped = _refugeeHelped = false;
        _escorting = false;
    }
}

/// <summary>T-023: драйвер просителей/беженцев.</summary>
public class BeggarsDriver : MonoBehaviour
{
    private void Update() => Beggars.Tick();
}