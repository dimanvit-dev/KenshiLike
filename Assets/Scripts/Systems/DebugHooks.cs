using UnityEngine;

/// <summary>
/// Скрытые флаги запуска для самопроверки систем Agent B без ввода с клавиатуры:
///   -loottest   — трупы и обыск по F (B-17);
///   -haggletest — торг и «Продать всё» без еды (B-18);
///   -torchtest  — факел у героя и волки (с -night), сводка [TorchTest] раз в 5 с (B-19);
///   -campshot   — герой в 24 м от ближайшего лагеря (кадр охраны у костра, с -night);
///   -bosstest   — главарь лагеря 3-го тира и деморализация (B-20), сводка [BossTest];
///   -chiefshot  — герой у лагеря 3-го тира (кадр главаря со знаменем).
/// Без флагов компонент не создаётся. Результаты — строки [LootTest], [HaggleTest], [TorchTest], [BossTest] в Player.log.
/// </summary>
public class DebugHooks : MonoBehaviour
{
    private static DebugHooks _instance;
    private static bool _loot, _haggle, _torch, _campShot, _boss, _chiefShot;
    private float _t;
    private int _lootStep, _haggleStep, _torchStep, _campStep, _bossStep;
    private float _nextTorchLog;

    // Перенос героя с «удержанием» над землёй, пока под ним не появится коллайдер чанка
    private static bool _holding;
    private static Vector3 _holdPos;
    private static float _holdLeft;

    public static void Ensure()
    {
        if (_instance != null) return;
        foreach (var arg in System.Environment.GetCommandLineArgs())
        {
            if (arg == "-loottest") _loot = true;
            else if (arg == "-haggletest") _haggle = true;
            else if (arg == "-torchtest") _torch = true;
            else if (arg == "-campshot") _campShot = true;
            else if (arg == "-bosstest") _boss = true;
            else if (arg == "-chiefshot") _chiefShot = true;
        }
        if (!_loot && !_haggle && !_torch && !_campShot && !_boss && !_chiefShot) return;
        _instance = new GameObject("DebugHooks").AddComponent<DebugHooks>();
    }

    /// <summary>
    /// Перенести героя в точку (ноги на groundPos.y). Прямая установка позиции не годится:
    /// CharacterController откатывает её к старой позе, а вдали от старта коллайдер чанка
    /// строится не сразу — герой проваливается. Поэтому герой держится над землёй до 5 с.
    /// </summary>
    public static void MovePlayer(Vector3 groundPos)
    {
        if (GameObject.Find("Player") == null) return;
        _holdPos = groundPos + Vector3.up * 1.2f;
        _holdLeft = 5f;
        _holding = true;
        Hold();
    }

    private static void Hold()
    {
        var player = GameObject.Find("Player");
        if (player == null) { _holding = false; return; }
        player.transform.position = _holdPos;
        Physics.SyncTransforms();

        RaycastHit hit;
        if (Physics.Raycast(_holdPos + Vector3.up * 0.5f, Vector3.down, out hit, 4f))
            _holding = false; // земля под ногами есть
    }

    private void Update()
    {
        _t += Time.deltaTime;

        if (_holding)
        {
            Hold();
            _holdLeft -= Time.deltaTime;
            if (_holdLeft <= 0f) _holding = false;
        }

        if (_loot)
        {
            // Шаги: 2 с — трупы у героя, 4 с — обыск и повторный обыск, 6 с — лимит трупов,
            // 70 с — первые трупы отлежали 60 с и ушли
            if (_lootStep == 0 && _t >= 2f) { _lootStep = 1; Debug.Log("[LootTest] " + CorpseLoot.SelfTest(0)); }
            else if (_lootStep == 1 && _t >= 4f) { _lootStep = 2; Debug.Log("[LootTest] " + CorpseLoot.SelfTest(1)); }
            else if (_lootStep == 2 && _t >= 6f) { _lootStep = 3; Debug.Log("[LootTest] " + CorpseLoot.SelfTest(2)); }
            else if (_lootStep == 3 && _t >= 70f) { _lootStep = 4; Debug.Log($"[LootTest] через 70 с трупов в мире: {CorpseLoot.Count}"); }
        }

        if (_haggle && _haggleStep == 0 && _t >= 2.5f)
        {
            _haggleStep = 1;
            Trader.SelfTest();
        }

        if (_torch)
        {
            // 1.5 с — факел в паре метров перед героем и 5 волков в 18 м: огонь должен их остановить;
            // дальше — сводка раз в 5 с (минимальное расстояние волк–огонь не должно опускаться ниже 6 м)
            if (_torchStep == 0 && _t >= 1.5f) { _torchStep = 1; _nextTorchLog = _t + 4f; SetupTorchTest(); }
            else if (_torchStep == 1 && _t >= _nextTorchLog) { _nextTorchLog = _t + 5f; LogTorchTest(); }
        }

        if (_campShot && _campStep == 0 && _t >= 1.5f)
        {
            _campStep = 1;
            MoveToCamp(false);
        }

        if (_chiefShot && _campStep == 0 && _t >= 1.5f)
        {
            _campStep = 1;
            MoveToCamp(true);
        }

        if (_boss && _bossStep == 0 && _t >= 2.5f)
        {
            _bossStep = 1;
            Debug.Log("[BossTest] " + BanditCamp.SelfTest());
        }
    }

    /// <summary>Герой в 24 м к югу от лагеря: ближайшего к старту или самого сильного лагеря 3-го тира (кадр главаря).</summary>
    private static void MoveToCamp(bool chieftainCamp)
    {
        var camps = BanditCamp.Camps;
        var player = GameObject.Find("Player");
        var world = WorldGenerator.Instance;
        if (camps.Count == 0 || player == null || world == null) return;

        BanditCamp.CampInfo pick = null;
        if (chieftainCamp)
        {
            foreach (var c in camps)
                if (c.tier >= 3 && (pick == null || c.tier > pick.tier)) pick = c;
        }
        else
        {
            float best = float.MaxValue;
            foreach (var c in camps)
            {
                float d = new Vector2(c.center.x - player.transform.position.x, c.center.z - player.transform.position.z).magnitude;
                if (d < best) { best = d; pick = c; }
            }
        }
        if (pick == null) return;

        Vector3 p = pick.center + new Vector3(0f, 0f, -24f); // к югу от лагеря: костёр перед героем
        p.y = world.GetHeight(p.x, p.z);
        MovePlayer(p);
        Debug.Log($"[CampShot] герой в 24 м к югу от лагеря {Factions.Russian(pick.faction)} тира {pick.tier} ({pick.center.x:0},{pick.center.z:0})");
    }

    private static void SetupTorchTest()
    {
        var player = GameObject.Find("Player");
        var world = WorldGenerator.Instance;
        if (player == null || world == null) return;

        Vector3 o = player.transform.position;
        if (DayNightCycle.IsNight)
        {
            // Ночью: факел в паре метров перед героем — волки должны остановиться огнём
            Vector3 torchPos = o + new Vector3(1.6f, 0f, 2.2f);
            torchPos.y = world.GetHeight(torchPos.x, torchPos.z);
            Torch.PlaceStatic(torchPos);
            for (int i = 0; i < 5; i++)
            {
                float x = o.x + (i - 2) * 2.5f;
                float z = o.z + 18f;
                var go = new GameObject("TorchTestWolf");
                go.transform.position = new Vector3(x, world.GetHeight(x, z), z);
                go.AddComponent<Wolf>();
            }
            Debug.Log("[TorchTest] у героя поставлен факел, 5 волков отпущены в 18 м к северу");
        }
        else
        {
            // Днём проверяем обратное: ни один факел не горит и света нет
            Debug.Log("[TorchTest] день: проверяем, что факелы не горят");
        }
    }

    private static void LogTorchTest()
    {
        float min = float.MaxValue;
        int near = 0;
        foreach (var w in Wolf.All)
        {
            if (w == null || w.IsDead) continue;
            min = Mathf.Min(min, w.FireDistance);
            if (w.HeldByFire) near++;
        }
        Debug.Log($"[TorchTest] факелов горит {Torch.LitCount}, со светом {Torch.LightCount}; волк–огонь мин. {min:0.0} м; " +
                  $"остановлено огнём {Wolf.FireRepels}, у огня сейчас {near}; охраны у костров {NightWatch.FireGuardCount}");
    }
}
