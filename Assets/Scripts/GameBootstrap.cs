using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Poi;

/// <summary>
/// Точка входа: собирает весь мир, игрока и камеру целиком из кода.
/// Сцена намеренно пустая — всё создаётся в Awake.
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    private WorldGenerator _world;

    // M43: NPC в мире реже — меньше стартовых волков и бродяг, 2 каравана, 6 роботов в руинах
    [SerializeField] private int wolfCount = 10;
    [SerializeField] private int banditCount = 6;    // одинокие бродяги; основные силы — в лагерях и у директора спавна

    private void Awake()
    {
        // Настройки читаем до создания камеры: разрешение и качество должны примениться раньше сцены
        Settings.Load();
        Settings.Apply();

        GameAudio.EnsureInit();

        // Новая игра: снаряжение и статы по умолчанию; сохранение ниже их перезапишет
        Equipment.EnsureDefaults();
        Stats.ResetForNewGame();
        GameProgress.ResetForNewGame(); // M30: классический опыт — сброс уровня/очков
        RegionHistory.GenerateForNewGame(); // T-028: процедурная история региона

        SetupLighting();

        var worldGo = new GameObject("World");
        _world = worldGo.AddComponent<WorldGenerator>();

        // Цикл дня/ночи и пыльные бури; система квестов (нейтральные NPC дают поручения)
        worldGo.AddComponent<DayNightCycle>();
        // Квесты и система диалогов загружаются сразу: quests.json создаётся при первом запуске
        _ = QuestSystem.Instance;
        QuestDatabase.EnsureLoaded();
        _ = RuinLoot.Instance; // тайники лута в руинах (Agent B)

        var camGo = SpawnCameraRig();
        Settings.Load();
        Settings.Apply();   // громкость, обзор, чувствительность (меню ESC)

        var player = SpawnPlayer();
        camGo.GetComponent<ThirdPersonCamera>().Target = player.transform;
        TutorialCamp.Build(_world); // M28: Школа новичка в Долине новичка (недалеко от точки старта)

        SpawnWolves();
        SpawnBandits();
        SpawnCamps();
        SpawnRuinsRobots();
        Cities.BuildAll(_world, _world.Seed); // города: стены, дома, рынок, стража и торговцы
        Tournament.Initialize(); // T-003: турниры на арене в городах
        Caravan.SpawnAll(2); // караваны между городами (или лагерями, если городов нет)
        NightWatch.Ensure();  // B-5: ночные стаи волков
        BountyHunters.Ensure(); // B-23: охотники за головами (месть фракций при репутации ≤ −25)
        AmbushManager.Ensure(); // B-32: бандитские засады на пустоши
        Pilgrim.Ensure(); // B-38: путник просит помощи
        WildHerd.Ensure(); // B-40: дикие вьючные животные
        CityRaidManager.Ensure(); // B-42: налёты на города
        Forage.Ensure(); // B-45: травы пустоши (сбор бинтов)
        WorldSounds.Ensure(); // B-71: звуки мира (костры, наковальни, добыча, стрелы)
        WanderingHealer.Ensure(); // B-68: странствующий лекарь (случайное событие)
        WanderingPedlar.Ensure(); // B-69: странствующий торговец-коробейник с ослом
        Contracts.Reset();         // T-014: новая игра — контракты сброшены
        NamedMercenaries.Reset();  // T-015: новая игра — именные наёмники сброшены
        NamedMercenaries.Ensure(); // T-015: монитор периодического спавна у городов
        var treasureGo = new GameObject("TreasureMap"); treasureGo.AddComponent<TreasureMap>(); // B-36: карта сокровищ

        // Директор населения: подсеивает новые группы и стычки фракций за пределами видимости
        var director = new GameObject("SpawnDirector").AddComponent<SpawnDirector>();
        director.Init(_world);

        // C-6/C-7: Менеджер достопримечательностей (POI) со стримингом по мере движения
        gameObject.AddComponent<PoiManager>();
        // Инициализация больше не нужна — стриминг происходит в PoiManager.Update
        // Poi.Arena.Initialize(_world, _world.Seed);
        // Poi.RuinFort.Initialize(_world, _world.Seed);
        // Poi.Shrine.Initialize(_world, _world.Seed);
        // Poi.TollBridge.Initialize(_world, _world.Seed);
        // Poi.CaravanStop.Initialize(_world, _world.Seed);

        // Стартовое меню: для тестов и автопилота — флаг -skipmenu
        bool skipMenu = HasArg("-skipmenu") || HasArg("-autopilot") || HasArg("--autopilot") || HasArg("-newgame")
                        || HasArg("-playtestbot") || HasArg("-playbot");

        // Загружаем сохранение, если оно есть (F5/F9 — вручную).
        // С флагом -newgame (новая игра из командной строки) прогресс гарантированно не грузится.
        // При обычном запуске с меню сейв не грузим до выбора игрока: «Новая игра» стартует
        // в этом же окне без перезапуска процесса, а «Загрузить» вызывает SaveSystem.LoadFrom.
        bool newGame = HasArg("-newgame");
        if (newGame) SaveSystem.Delete();

        bool loaded = false;
        if (skipMenu)
        {
            loaded = !newGame && SaveSystem.Load();
            if (loaded) ApplyLoadedGameState();
            else ApplyNewGameState(HasArg("-skiptutorial"));
        }

        gameObject.AddComponent<ControlsHint>();
        // M40 (T-306): экран Destiny Board (F4) и отслеживание зоны героя
        gameObject.AddComponent<DestinyBoardUI>();
        gameObject.AddComponent<ZoneInfoDriver>();
        gameObject.AddComponent<MountDriver>();
        // M40 (HB12): трекер мастерства (T-309), пограничные знаки тиров (T-318)
        gameObject.AddComponent<MasteryTickerDriver>();
        gameObject.AddComponent<ZoneMarkersDriver>();
        // M40 (HB15): UI доски заказов города (T-346, клавиша B) — отключено временно для отладки
        // gameObject.AddComponent<MarketOrdersUI>();
        // M40 (HB17): драйвер предупреждений о зонах (T-356)
        gameObject.AddComponent<ZoneRiskWarningDriver>();
        // M40 (HB19): визуальные модули убежища (T-366), экран убежища F6 (T-367)
        gameObject.AddComponent<HideoutVisualDriver>();
        gameObject.AddComponent<HideoutUI>();
        // M40 (HB21): вход в подземелье по F (T-375)
        gameObject.AddComponent<DungeonEntranceDriver>();
        gameObject.AddComponent<LootBeamDriver>(); // T-383 (HB23): вращение столбов света над лутом
        if (HasArg("-destinytest")) gameObject.AddComponent<DestinySelfTest>();
        if (HasArg("-hb12test")) gameObject.AddComponent<HB12SelfTest>();
        if (HasArg("-hb13test")) gameObject.AddComponent<HB13SelfTest>();
        if (HasArg("-hb14test")) gameObject.AddComponent<HB14SelfTest>();
        if (HasArg("-hb15test")) gameObject.AddComponent<HB15SelfTest>();
        if (HasArg("-hb16test")) gameObject.AddComponent<HB16SelfTest>();
        if (HasArg("-hb17test")) gameObject.AddComponent<HB17SelfTest>();
        if (HasArg("-hb18test")) gameObject.AddComponent<HB18SelfTest>();
        if (HasArg("-hb19test")) gameObject.AddComponent<HB19SelfTest>();
        if (HasArg("-hb20test")) gameObject.AddComponent<HB20SelfTest>();
        if (HasArg("-hb21test")) gameObject.AddComponent<HB21SelfTest>();
        if (HasArg("-hb22test")) gameObject.AddComponent<HB22SelfTest>();
        if (HasArg("-hb23test")) gameObject.AddComponent<HB23SelfTest>();

        // M28: самопроверка Долины новичка, Школы новичка и обучения
        if (HasArg("-tutorialtest")) gameObject.AddComponent<TutorialSelfTest>();
        // M31: самопроверки взмаха героя и видимости воды
        if (HasArg("-heroswingtest")) gameObject.AddComponent<HeroSwingTest>();
        if (HasArg("-watervisibilitytest")) gameObject.AddComponent<WaterVisibilityTest>();
        // M39: бот-игрок для автоматического тестирования игры (см. Tools\playtest.ps1)
        if (HasArg("-playtestbot") || HasArg("-playbot")) gameObject.AddComponent<PlaytestBot>();

        InvokeRepeating(nameof(Diagnose), 1.5f, 15f);
        InvokeRepeating(nameof(AutoSave), 120f, 120f);
        InvokeRepeating(nameof(CampRespawn), 90f, 90f); // B-4: лагерь не вымирает

        // Стартовое меню (новая игра / загрузить / настройки / выход). Для тестов и автопилота — флаг -skipmenu
        if (!skipMenu) gameObject.AddComponent<MainMenu>();
    }

    private bool _gameStarted;

    /// <summary>Старт новой игры (из меню или флагов -newgame/-skipmenu): свежие статы и набор новичка.</summary>
    private void ApplyNewGameState(bool skipTutorial)
    {
        skipTutorial = skipTutorial || HasArg("-skiptutorial");
        Debug.Log($"[Game] новая игра: skipTutorial={skipTutorial}, в том же процессе");
        // M28: новая игра начинается в Долине новичка — набор новичка для обучения еде и торговле
        Tutorial.OnGameStart(true);
        Inventory.Add("золото", 80, false);
        Inventory.Add(Hunger.Bread, 2, false);
        Inventory.Add(Hunger.DriedMeat, 1, false);
        if (skipTutorial) Tutorial.Skip();
        ControlsHint.Notice(skipTutorial
            ? "Новая игра: обучение пропущено. В рюкзаке набор новичка — 80 золота, еда и бинты"
            : "Новая игра: Долина новичка. В рюкзаке набор новичка — 80 золота, еда и бинты");
        _gameStarted = true;
    }

    /// <summary>Завершение загрузки сохранения (после SaveSystem.Load/LoadFrom).</summary>
    private void ApplyLoadedGameState()
    {
        Debug.Log($"[Game] сохранение загружено: слот {SaveSystem.Slot}");
        ControlsHint.Notice("Сохранение загружено (F5 — сохранить)");
        Tutorial.OnGameStart(false); // M28: обучение продолжается с сохранённой маски

        // Побеждённый Страж руин не возвращается после загрузки сохранения
        if (GameProgress.BossKilled)
        {
            int removedBosses = 0;
            foreach (var robot in FindObjectsOfType<Robot>())
                if (robot.IsBoss && !robot.IsDead) { robot.SilentRemove(); removedBosses++; }
            if (removedBosses > 0)
                Debug.Log("[Ruins] Страж руин уже побеждён — убран после загрузки сохранения");
        }
        _gameStarted = true;
    }

    /// <summary>«Новая игра» из стартового меню: без перезапуска окна, мир уже построен.</summary>
    public void StartNewGameFromMenu(bool skipTutorial)
    {
        SaveSystem.Delete();
        ApplyNewGameState(skipTutorial);
    }

    /// <summary>«Загрузить» из стартового меню: слот 1..3.</summary>
    public bool LoadFromMenu(int slot)
    {
        if (!SaveSystem.LoadFrom(slot)) return false;
        ApplyLoadedGameState();
        return true;
    }

    /// <summary>Есть ли такой флаг в командной строке процесса.</summary>
    private static bool HasArg(string name)
    {
        foreach (var arg in System.Environment.GetCommandLineArgs())
            if (arg == name) return true;
        return false;
    }

    /// <summary>B-4: у каждого лагеря держится минимум 3 живых бандита.</summary>
    private void CampRespawn()
    {
        if (ControlsHint.IsGameOver) return;
        BanditCamp.RespawnTick(_world);
    }

    /// <summary>Автосохранение раз в две минуты: прогресс не теряется при закрытии игры.</summary>
    private void AutoSave()
    {
        if (!_gameStarted || MainMenu.IsOpen || ControlsHint.IsGameOver) return;
        SaveSystem.Save();
    }

    /// <summary>Рантайм-диагностика: пишет в Player.log, что мир реально построен и материалы валидны.</summary>
    private void Diagnose()
    {
        var cam = Camera.main;
        var player = GameObject.Find("Player");
        var renderers = FindObjectsOfType<MeshRenderer>();
        int valid = 0;
        foreach (var r in renderers)
            if (r.sharedMaterial != null && r.sharedMaterial.shader != null) valid++;

        float nearestWolf = -1f;
        if (player != null)
        {
            var wolves = FindObjectsOfType<Wolf>();
            float best = float.MaxValue;
            foreach (var w in wolves)
            {
                if (!w.gameObject.activeInHierarchy) continue;
                float d = Vector3.Distance(w.transform.position, player.transform.position);
                if (d < best) best = d;
            }
            if (wolves.Length > 0) nearestWolf = best;
        }

        int deadBandits = 0, deadWolves = 0;
        foreach (var b in FindObjectsOfType<Bandit>()) if (b.IsDead) deadBandits++;
        foreach (var w in FindObjectsOfType<Wolf>()) if (w.IsDead) deadWolves++;

        float groundAtSpawn = _world != null ? _world.GetHeight(0f, 0f) : 0f;
        var playerCombat = player != null ? player.GetComponent<SwordCombat>() : null;
        string loadout = playerCombat != null
            ? $"hp={playerCombat.Health:0}/{playerCombat.MaxHealth:0}, оружие={Equipment.Weapon.Name} (урон {playerCombat.AttackDamage:0}, " +
              $"задержка {playerCombat.AttackCooldown:0.00}), броня={Equipment.Armor.Name}, " +
              $"сила={Stats.Level(Stats.Kind.Strength)}, ловкость={Stats.Level(Stats.Kind.Dexterity)}, " +
              $"стойкость={Stats.Level(Stats.Kind.Toughness)}, меч={Stats.Level(Stats.Kind.SwordSkill)}, " +
              $"бинтов={Inventory.Get(Healing.BandageItem)}, уровень={GameProgress.PlayerLevel}, опыт={GameProgress.Xp}/{GameProgress.XpForNext}, убито={GameProgress.BanditsKilled}, " +
              $"волков убито={Wolf.KillCount}, попаданий={SwordCombat.HitsLanded}, парирований={playerCombat.Parries}, " +
              $"ударов={SwordCombat.Attacks} (в дистанции {SwordCombat.EnemiesInRange}, в конусе {SwordCombat.EnemiesInCone}), " +
              $"тревога={Ambience.ThreatLevel:0.00}, " +
              $"раны={Wounds.ArmSeverity}/{Wounds.LegSeverity}, сытость={Hunger.Value:0}, " +
              $"износ={Equipment.WeaponDurability * 100f:0}/{Equipment.ArmorDurability * 100f:0}, заточка=+{Equipment.WeaponSharpen * 5}%, " +
              $"отмены_поворота_камерой={PlayerController.CameraFacingOverrides}, " +
              $"авто={(AutoPilot.Active ? "вкл: " + AutoPilot.Goal : "выкл")}"
            : "игрок без SwordCombat";

        // Диагностика ориентации: 1 — спина к камере (норма для вида от третьего лица),
        // -1 — лицо к камере (значит модель развёрнута относительно transform.forward)
        float faceCam = 0f;
        if (cam != null && player != null)
            faceCam = Vector3.Dot(player.transform.forward, cam.transform.forward);

        Debug.Log($"[DIAG] MeshRenderer={renderers.Length}, валидных материалов={valid}, " +
                  $"бандитов={FindObjectsOfType<Bandit>().Length} (мертвых={deadBandits}, живых={SpawnDirector.AliveBandits()}), " +
                  $"волков={FindObjectsOfType<Wolf>().Length} (мертвых={deadWolves}, живых={SpawnDirector.AliveWolves()}), " +
                  $"роботов={Robot.AliveCount}, зарядов={Robot.BoltsFired}, станций={CraftingStation.All.Count}, " +
                  $"стычек={SpawnDirector.ActiveSkirmishes()}, спутников={Companion.AliveCount}, пленных={Prisoners.AliveCount}, зверей={FindObjectsOfType<WildBeast>().Length}, " +
                  $"арен={PoiManager.Count(PoiKind.Arena)}, фортов={PoiManager.Count(PoiKind.RuinFort)}, " +
                  $"святилищ={PoiManager.Count(PoiKind.Shrine)}, мостов={PoiManager.Count(PoiKind.TollBridge)}, " +
                  $"стоянок={PoiManager.Count(PoiKind.CaravanStop)}, оазисов={PoiManager.Count(PoiKind.Oasis)}, башен={PoiManager.Count(PoiKind.Watchtower)}, каменоломен={Poi.Quarry.Count}, " +
                  $"нокаут={(Knockout.IsDowned ? "да" : "нет")}, " +
                  $"скрытность={(Stealth.IsSneaking ? "да" : "нет")} (в_спину={Stealth.Backstabs}, визуал={Stealth.Visual:0.00}), " +
                  $"шейдер={(GameShaders.Diffuse != null ? "OK" : "NULL")}, персонаж_текстур={GameShaders.CharacterTextureCount}/6, персонаж_масок={GameShaders.CharacterPackedCount}/6, земля_текстур={GameShaders.TerrainTextureCount}/5, земля_нормалей={GameShaders.TerrainNormalCount}/5, земля_масок={GameShaders.TerrainPackedCount}/5, земля_вариантов={GameShaders.TerrainVariantCount}/5, проп_текстур={GameShaders.PropTextureCount}/4, проп_нормалей={GameShaders.PropNormalCount}/4, проп_масок={GameShaders.PropPackedCount}/4, проп_вариантов={GameShaders.PropVariantCount}/4, общих_текстур={GameShaders.SharedTextureCount}/4, " +
                  $"player={(player != null ? player.transform.position.ToString() : "нет")}, " +
                  $"camera={(cam != null ? cam.transform.position.ToString() : "нет")}, " +
                  $"groundAtSpawn={groundAtSpawn:F2}, nearestWolf={nearestWolf:F1}m, глубина_воды={PlayerController.WaterDepth:0.0}, плывёт={(PlayerController.Swimming ? "да" : "нет")}, биом={(player != null && _world != null ? BiomeMap.Russian(_world.BiomeAt(player.transform.position.x, player.transform.position.z)) : "?")}, чанков={(_world != null ? _world.ChunkCount : -1)}, городов={Cities.All.Count}, тайников-руин={RuinLoot.SpotCount}, лицо_к_камере={faceCam:0.00}, {loadout}");
    }

    private void SetupLighting()
    {
        // Цвет тумана/неба у горизонта задаётся шейдером Sky; фон камеры — запасной.

        var lightGo = new GameObject("Directional Light");
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.82f;
        light.shadowBias = 0.05f;
        light.shadowNormalBias = 0.35f;
        light.color = new Color(1f, 0.93f, 0.80f);   // тёплое пыльное солнце
        DayNightCycle.SunOverride = light;            // D-03: солнце явно, не через FindObjectOfType

        // Пыльная дымка пустоши: тёплый туман, чуть ближе — атмосфера Kenshi
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.70f, 0.62f, 0.48f);
        RenderSettings.fogStartDistance = 40f;
        RenderSettings.fogEndDistance = 210f;

        // M32: трёхцветный ambient (небо/горизонт/земля) вместо плоского —
        // объём в тенях и на склонах; DayNightCycle обновляет цвета по времени суток.
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.45f, 0.55f, 0.68f);
        RenderSettings.ambientEquatorColor = new Color(0.55f, 0.49f, 0.40f);
        RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.20f);
    }

    private GameObject SpawnPlayer()
    {
        // Корень игрока пустой: визуал (самурай) строит компонент Samurai
        var go = new GameObject("Player");
        go.transform.position = new Vector3(0f, _world.GetHeight(0f, 0f) + 1.2f, 0f);

        go.AddComponent<CharacterController>();
        go.AddComponent<PlayerController>();
        go.AddComponent<Samurai>();
        go.AddComponent<Knockout>();  // должен быть до SwordCombat: тот кэширует ссылку
        var combat = go.AddComponent<SwordCombat>();
        go.AddComponent<AdventureStats>(); // P — статистика приключения
        go.AddComponent<FactionJournal>(); // J — журнал отношений фракций (T-009)
        go.AddComponent<SquadScreen>();   // O — экран отряда: роли и статы спутников (T-018)
        go.AddComponent<StoryTeller>();  // I — лента событий рассказчика: напряжение и прогнозы (T-019)
        go.AddComponent<HeroMoodDriver>(); // T-020: драйвер настроения и срывов
        go.AddComponent<TemperatureDriver>(); // T-021: драйвер температуры и простуды
        go.AddComponent<CaravanVisitorDriver>(); // T-022: визиты караванов на стоянку
        go.AddComponent<BeggarsDriver>(); // T-023: просители и беженцы
        go.AddComponent<WorldEventFeedUI>(); // T-027: лента мировых событий (U)
        go.AddComponent<ArtifactsDriver>(); // T-029: именные артефакты и реликвии
        go.AddComponent<RuinsBooksDriver>(); // T-030: книги и летописи в руинах
        go.AddComponent<FactionVengeanceDriver>(); // T-032: отряды мстителей фракций
        go.AddComponent<BiomeAnomaliesDriver>(); // T-033: редкие малые биомы-аномалии
        go.AddComponent<PoiCaptureDriver>(); // T-035: смена владельцев POI
        go.AddComponent<AnomalyZonesDriver>(); // T-036: аномальные зоны
        go.AddComponent<StashCachesDriver>(); // T-037: тайники с записками
        go.AddComponent<GuidesDriver>(); // T-038: проводники
        go.AddComponent<EmissionsDriver>(); // T-039: выбросы
        go.AddComponent<StalkerCampsDriver>(); // T-040: стоянки сталкеров
        go.AddComponent<NightMutantsDriver>(); // T-041: ночные мутанты
        go.AddComponent<HazardZonesDriver>(); // T-042: вредные участки
        go.AddComponent<ExpeditionDriver>(); // T-044: экспедиции
        go.AddComponent<NoiseSystemDriver>(); // T-045: шум и привлекательность
        go.AddComponent<InfectionsDriver>(); // T-047: инфекции
        go.AddComponent<ContainerLootDriver>(); // T-048: обыск контейнеров
        go.AddComponent<WeatherDriver>(); // T-051: погода
        go.AddComponent<WeatherVisuals>(); // M37: визуал погоды (дождь, туман, облачность)
        go.AddComponent<SurvivorsDriver>(); // T-052: выжившие соседи
        go.AddComponent<JourneyDriver>(); // T-053: дорога как испытание
        go.AddComponent<DampnessDriver>(); // T-054: сырость
        go.AddComponent<WildCampDriver>(); // T-055: привалы в дикой местности
        go.AddComponent<FogOfWarDriver>(); // T-057: туман войны
        go.AddComponent<FactionMembershipDriver>(); // T-059: членство во фракции
        go.AddComponent<SquadSupplyDriver>(); // T-061: снабжение отряда
        go.AddComponent<ContrabandDriver>(); // T-063: контрабанда и блокады
        go.AddComponent<SalvageDriver>(); // T-064: сальваж обломков
        go.AddComponent<IntelDriver>(); // T-065: разведка и слухи
        go.AddComponent<RoadblocksDriver>(); // T-067: патрули и блокпосты
        go.AddComponent<VerticalLocationsDriver>(); // T-070: вертикальные локации
        go.AddComponent<SkillTrainersDriver>(); // T-072: учителя навыков
        go.AddComponent<PoiStoriesDriver>(); // T-073: мини-истории в POI
        go.AddComponent<SecretPassagesDriver>(); // T-075: секретные проходы
        go.AddComponent<CitySiegeDriver>(); // T-076: осада города
        go.AddComponent<NemesisDriver>(); // T-077: немезида — именные главари
        go.AddComponent<DuelsDriver>(); // T-078: дуэли с главарями
        go.AddComponent<StrangerEncountersDriver>(); // T-085: случайные встречи-незнакомцы
        go.AddComponent<MissingPersonsDriver>(); // T-090: расследования и поиски пропавших
        go.AddComponent<FoodSpoilageDriver>(); // T-094: порча продуктов
        go.AddComponent<MapMarksDriver>(); // T-095: ручные метки (клавиша M)
        go.AddComponent<PredatorTracksDriver>(); // T-096: следы хищников
        go.AddComponent<SignalSmokeDriver>(); // T-099: сигнальный дым (клавиша G)
        go.AddComponent<TrapsDriver>();       // T-104: ловушки и капканы
        go.AddComponent<ContractsDriver>(); // L — доска контрактов (T-014)
        go.AddComponent<Healing>();   // H — перевязка бинтом (и обработка ран)
        go.AddComponent<Hunger>();    // B — еда, сытость и истощение
        Wounds.Clear();               // новая игра: герой без ран
        Hunger.ResetForNewGame();
        // M40 (T-310): сброс мастерства и Destiny Board в новой игре
        WeaponMastery.ResetAll();
        ArmorMastery.ResetAll();
        CraftMastery.ResetAll();
        DestinyBoard.ResetAll();
        // M40 (HB12): трекер мастерства, инструменты, тирные ресурсы, пограничные знаки
        MasteryTicker.ResetForNewGame();
        Tools.ResetForNewGame();
        ZoneResources.ResetForNewGame();
        ZoneMarkers.ClearForNewGame();
        // M40 (HB13): качество/износ, тиры маунтов, повозка, риск груза, караваны
        QualityWear.ResetForNewGame();
        MountTiers.ResetForNewGame();
        WagonTransport.ResetForNewGame();
        CargoRisk.ResetForNewGame();
        Caravan.ResetForNewGame();
        // M40 (HB14): специализация городов, доска заказов, стойла, перевозка груза
        CityEconomy.ResetForNewGame();
        MarketOrders.ResetForNewGame();
        Stables.ResetForNewGame();
        TransportQuests.ResetForNewGame();
        // M40 (HB15): разведка цен, слухи, торговая карта
        PriceIntel.ResetForNewGame();
        TradeRumors.ResetForNewGame();
        // M40 (HB16): режимы зон, риск лута, ордера игрока, пошлины
        ZoneRisk.ResetForNewGame();
        LootRisk.ResetForNewGame();
        PlayerOrders.ResetForNewGame();
        TradeDuty.ResetForNewGame();
        // M40 (HB17): страхование снаряжения, предупреждения о зонах
        ItemInsurance.ResetForNewGame();
        ZoneRiskWarningState.ResetForNewGame();
        // M40 (HB18): розыск, бонус за риск, статистика риска, тиры убежища, модули
        OutlawHeat.ResetForNewGame();
        RiskReward.ResetForNewGame();
        AdventureStats.ResetRiskStatsForNewGame();
        HideoutTiers.ResetForNewGame();
        HideoutModules.ResetForNewGame();
        // M40 (HB19): рабочие убежища, содержание, склад, визуалы, UI
        HideoutWorkers.ResetForNewGame();
        HideoutUpkeep.ResetForNewGame();
        StashTabs.ResetForNewGame();
        HideoutVisuals.ResetForNewGame();
        // M40 (HB20): рейды, DungeonRun, DungeonFloors
        HideoutRaids.ResetForNewGame();
        DungeonRun.ResetForNewGame();
        DungeonFloors.ResetForNewGame();
        // M40 (HB21): модификаторы, таймер, вход в подземелье, награды
        DungeonModifiers.ResetForNewGame();
        DungeonTimer.ResetForNewGame();
        DungeonEntrance.ResetForNewGame();
        DungeonRewards.ResetForNewGame();
        // M40 (HB22): порталы, ловушки, лента навыков, звуки редкости, статистика забегов
        DungeonPortals.ResetForNewGame();
        DungeonTraps.ResetForNewGame();
        SkillFeed.ResetForNewGame();
        RaritySfx.ResetForNewGame();
        AdventureStats.ResetDungeonStatsForNewGame();
        // M40 (HB23): столб света над лутом
        LootBeam.ResetForNewGame();
        ZoneInfo.Reset();
        Equipment.ResetQualityAndEnchant();
        AdventureStats.ResetZonesForNewGame();
        MountCarry.ResetForNewGame();
        HeroMood.ResetForNewGame();
        Temperature.ResetForNewGame();
        CaravanVisitor.ResetForNewGame();
        Beggars.ResetForNewGame();
        WorldEventFeed.ResetForNewGame();
        RegionHistory.ResetForNewGame(); // T-028: сброс легенд региона
        Artifacts.ResetForNewGame();     // T-029: сброс артефактов
        RuinsBooks.ResetForNewGame();    // T-030: сброс книг
        FactionVengeance.ResetForNewGame(); // T-032: сброс мстителей
        BiomeAnomalies.ResetForNewGame();   // T-033: сброс аномалий
        PoiCapture.ResetForNewGame();       // T-035: сброс захватов
        AnomalyZones.ResetForNewGame();    // T-036: сброс аномальных зон
        StashCaches.ResetForNewGame();     // T-037: сброс тайников
        Guides.ResetForNewGame();            // T-038: сброс проводников
        Emissions.ResetForNewGame();         // T-039: сброс выбросов
        StalkerCamps.ResetForNewGame();      // T-040: сброс стоянок
        NightMutants.ResetForNewGame();      // T-041: сброс ночных мутантов
        HazardZones.ResetForNewGame();        // T-042: сброс вредных зон
        Expedition.ResetForNewGame();         // T-044: сброс экспедиций
        NoiseSystem.ResetForNewGame();        // T-045: сброс шума
        Infections.ResetForNewGame();         // T-047: сброс инфекций
        ContainerLoot.ResetForNewGame();      // T-048: сброс контейнеров
        Weight.ResetForNewGame();              // T-049: сброс веса
        Weather.ResetForNewGame();             // T-051: сброс погоды
        Survivors.ResetForNewGame();            // T-052: сброс выживших
        Journey.ResetForNewGame();               // T-053: сброс путешествий
        Dampness.ResetForNewGame();              // T-054: сброс сырости
        WildCamp.ResetForNewGame();               // T-055: сброс привалов
        FogOfWar.ResetForNewGame();               // T-057: сброс тумана войны
        FactionMembership.ResetForNewGame();       // T-059: сброс членства
        Crafting.CraftCount = 0;                   // T-059: сброс счётчика крафта
        SquadSupply.ResetForNewGame();             // T-061: сброс снабжения
        Contraband.ResetForNewGame();              // T-063: сброс контрабанды
        Salvage.ResetForNewGame();                 // T-064: сброс обломков
        Salvage.GenerateForNewGame();              // T-064: генерация обломков
        Intel.ResetForNewGame();                    // T-065: сброс разведки
        Roadblocks.ResetForNewGame();                // T-067: сброс блокпостов
        VerticalLocations.ResetForNewGame();          // T-070: сброс вертикальных локаций
        VerticalLocations.GenerateForNewGame();       // T-070: генерация вертикальных локаций
        SkillTrainers.ResetForNewGame();              // T-072: сброс учителей
        SkillTrainers.GenerateForNewGame();           // T-072: генерация учителей
        PoiStories.ResetForNewGame();                 // T-073: сброс историй
        PoiStories.GenerateForNewGame();              // T-073: генерация историй
        SecretPassages.ResetForNewGame();             // T-075: сброс секретов
        SecretPassages.GenerateForNewGame();          // T-075: генерация секретов
        CitySiege.ResetForNewGame();                  // T-076: сброс осад
        Nemesis.ResetForNewGame();                    // T-077: сброс немезид
        Duels.ResetForNewGame();                       // T-078: сброс дуэлей
        CampHierarchy.ResetForNewGame();               // T-079: сброс иерархии лагеря
        Informants.ResetForNewGame();                  // T-080: сброс информаторов
        Betrayal.ResetForNewGame();                    // T-081: сброс предательств
        ChiefStyles.ResetForNewGame();                 // T-082: сброс стилей главарей
        AssaultArmy.ResetForNewGame();                 // T-083: сброс армии штурма
        ChiefBoard.ResetForNewGame();                 // T-084: сброс доски слухов
        StrangerEncounters.ResetForNewGame();      // T-085: сброс встреч-незнакомцев
        Hunting.ResetForNewGame();                  // T-087: сброс охоты
        BountyTracker.ResetForNewGame();            // T-088: сброс наград за голову
        PackAnimals.ResetForNewGame();              // T-089: сброс вьючных животных
        MissingPersons.ResetForNewGame();          // T-090: сброс расследований
        HeroJournal.ResetForNewGame();              // T-091: сброс дневника героя
        BiomeClothing.ResetForNewGame();            // T-092: сброс комфорта одежды
        FoodSpoilage.ResetForNewGame();             // T-094: сброс порчи еды
        MapMarks.ResetForNewGame();                 // T-095: сброс ручных меток
        Disarm.ResetForNewGame();                   // T-102: сброс обезоруживания
        Alchemy.ResetForNewGame();                  // T-103: сброс алхимии
        Traps.ResetForNewGame();                    // T-104: сброс ловушек
        CampBase.ResetForNewGame();                  // T-105: сброс лагеря-базы
        Overlook.ResetForNewGame();                  // T-106: сброс точек обзора
        Stances.ResetForNewGame();                   // T-107: сброс стоек
        Investments.ResetForNewGame();               // T-108: сброс инвестиций
        Pickpocket.ResetForNewGame();                // T-109: сброс краж
        FactionWar.ResetForNewGame();                // T-110: сброс войн фракций
        RivalMercs.ResetForNewGame();                // T-111: сброс наёмников
        HeroTitles.ResetForNewGame();                // T-112: сброс титулов
        Hostages.ResetForNewGame();                  // T-113: сброс заложников
        SquadMedic.ResetForNewGame();                // T-114: сброс лекаря
        SquadBanner.ResetForNewGame();               // T-115: сброс знамени
        PrisonerRecruit.ResetForNewGame();           // T-116: сброс вербовки
        Fords.ResetForNewGame();                     // T-117: сброс переправ
        ShieldBreak.ResetForNewGame();               // T-118: сброс щитов
        ShieldRepair.ResetForNewGame();              // T-118: сброс ремонта щитов
        WarCry.ResetForNewGame();                    // T-119: сброс клича
        Stun.ResetForNewGame();                      // T-120: сброс оглушения
        Helmet.ResetForNewGame();                    // T-121: сброс шлема
        AlarmHorn.ResetForNewGame();                 // T-122: сброс рога тревоги
        Specialists.ResetForNewGame();               // T-123: сброс специалистов
        CompanionWounds.ResetForNewGame();           // T-124: сброс ран спутников
        AimedStrike.ResetForNewGame();               // T-125: сброс прицельных ударов
        Delegations.ResetForNewGame();               // T-126: сброс делегаций
        Festivals.ResetForNewGame();                 // T-127: сброс ярмарок
        Fatigue.ResetForNewGame();                   // T-128: сброс усталости
        Mentorship.ResetForNewGame();                // T-129: сброс наставничества
        SettlementEmergencies.ResetForNewGame();     // T-130: сброс ЧП
        Pets.ResetForNewGame();                      // T-131: сброс питомцев
        Epidemics.ResetForNewGame();                 // T-132: сброс эпидемий
        Calendar.ResetForNewGame();                   // T-133: сброс календаря
        Caves.ResetForNewGame();                     // T-134: сброс пещер
        Smelting.ResetForNewGame();                  // T-135: сброс плавки
        Trials.ResetForNewGame();                    // T-136: сброс судов
        StormDamage.ResetForNewGame();               // T-137: сброс разрушений
        Gems.ResetForNewGame();                     // T-138: сброс самоцветов
        Mines.ResetForNewGame();                    // T-139: сброс шахт
        Idols.ResetForNewGame();                    // T-140: сброс идолов
        NobleHouses.ResetForNewGame();              // T-141: сброс дворянских домов
        Barter.ResetForNewGame();                   // T-146: сброс бартера
        MutantLairs.ResetForNewGame();             // T-147: сброс логов мутантов
        Technician.ResetForNewGame();               // T-148: сброс техника
        OldMaps.ResetForNewGame();                 // T-149: сброс старых карт
        Barricades.ResetForNewGame();              // T-150: сброс баррикад
        Generator.ResetForNewGame();                // T-151: сброс генератора
        Fishing.ResetForNewGame();                  // T-152: сброс рыбалки
        Cooking.ResetForNewGame();                  // T-152: сброс готовки
        Radio.ResetForNewGame();                   // T-153: сброс радио
        ClothingRepair.ResetForNewGame();          // T-154: сброс одежды
        RaiderRaid.ResetForNewGame();             // T-155: сброс набегов
        Stamina.ResetForNewGame();                 // T-156: сброс выносливости
        Compass.ResetForNewGame();                  // T-157: сброс компаса
        Courier.ResetForNewGame();                  // T-158: сброс курьера
        Experiments.ResetForNewGame();              // T-159: сброс экспериментов
        RuinsPuzzles.ResetForNewGame();            // T-160: сброс руин
        Housing.ResetForNewGame();                  // T-161: сброс жилья
        TradePacts.ResetForNewGame();              // T-162: сброс пактов
        Auctions.ResetForNewGame();                  // T-163: сброс аукционов
        Debts.ResetForNewGame();                    // T-164: сброс долгов
        PriceExchange.ResetForNewGame();            // T-165: сброс биржи
        CaravanOfficers.ResetForNewGame();          // T-166: сброс офицеров
        Disinformation.ResetForNewGame();          // T-167: сброс слухов
        Factory.ResetForNewGame();                  // T-168: сброс факторий
        NightGates.ResetForNewGame();               // T-169: сброс ворот
        CompanionQuests.ResetForNewGame();          // T-170: сброс квестов
        ReputationBonus.ResetForNewGame();          // T-171: сброс репутации
        Shrines.ResetForNewGame();                  // T-172: сброс святилищ
        BowCrafting.ResetForNewGame();              // T-173: сброс луков
        Gangs.ResetForNewGame();                    // T-174: сброс банд
        CityProjects.ResetForNewGame();             // T-175: сброс проектов
        Libraries.ResetForNewGame();                  // T-176: сброс библиотек
        Bestiary.ResetForNewGame();                  // T-177: сброс бестиария
        BanditFear.ResetForNewGame();               // T-178: сброс страха
        NightSabotage.ResetForNewGame();            // T-179: сброс диверсий
        RivalHunters.ResetForNewGame();            // T-180: сброс охотников
        LegendaryTrophies.ResetForNewGame();        // T-181: сброс трофеев
        Masquerade.ResetForNewGame();              // T-182: сброс маскировки
        Hitmen.ResetForNewGame();                   // T-183: сброс убийц
        UndergroundFights.ResetForNewGame();        // T-184: сброс боёв
        StreetScenes.ResetForNewGame();            // T-185: сброс сценок
        LocalMemory.ResetForNewGame();              // T-186: сброс памяти
        Robberies.ResetForNewGame();               // T-187: сброс ограблений
        LegendaryBeasts.ResetForNewGame();         // T-188: сброс зверей
        WildHorses.ResetForNewGame();              // T-189: сброс лошадей
        HorseRaces.ResetForNewGame();              // T-190: сброс скачек
        TavernGames.ResetForNewGame();              // T-191: сброс игр
        JailEscape.ResetForNewGame();               // T-192: сброс тюрьмы
        ColdWater.ResetForNewGame();                // T-193: сброс холодной воды
        FieldSurgery.ResetForNewGame();            // T-194: сброс операций
        ToolWear.ResetForNewGame();                 // T-195: сброс инструментов
        NaturalShelters.ResetForNewGame();          // T-196: сброс укрытий
        Foraging.ResetForNewGame();                  // T-197: сброс собирательства
        WindStealth.ResetForNewGame();              // T-198: сброс скрытности
        WeatherForecast.ResetForNewGame();          // T-199: сброс прогноза
        MeatCuring.ResetForNewGame();               // T-200: сброс вяления
        TeamTournaments.ResetForNewGame();          // T-201: сброс турниров
        SiegeEngines.ResetForNewGame();             // T-202: сброс осадных орудий
        Fiefs.ResetForNewGame();                    // T-203: сброс феодов
        Interrogate.ResetForNewGame();              // T-205: сброс допроса
        Privateers.ResetForNewGame();               // T-206: сброс каперских грамот
        Militia.ResetForNewGame();                  // T-207: сброс ополчения
        FactionBattles.ResetForNewGame();           // T-208: сброс полевых битв
        CavalryCharge.ResetForNewGame();            // T-209: сброс кавалерии
        SpecialArrows.ResetForNewGame();            // T-210: сброс особых стрел
        CompanionSpecialization.ResetForNewGame();  // T-211: сброс специализаций
        FieldFortifications.ResetForNewGame();      // T-212: сброс укреплений
        SquadSpecialization.ResetForNewGame();      // T-213: сброс пути отряда
        Prosthetics.ResetForNewGame();              // T-214: сброс протезов
        ShieldWall.ResetForNewGame();               // T-215: сброс стены щитов
        Scouting.ResetForNewGame();                 // T-216: сброс разведки
        RoomFurnishing.ResetForNewGame();           // T-218: сброс обстановки
        Infirmary.ResetForNewGame();                // T-219: сброс лазарета
        AnimalFarm.ResetForNewGame();               // T-220: сброс фермы
        ReligionCults.ResetForNewGame();            // T-222: сброс религии
        Disasters.ResetForNewGame();                // T-223: сброс бедствий
        BlueprintQueue.ResetForNewGame();           // T-224: сброс чертежей
        RobotCompanion.ResetForNewGame();           // T-225: сброс робота
        MultiStoryBuildings.ResetForNewGame();      // T-226: сброс построек
        Mechanisms.ResetForNewGame();               // T-227: сброс механизмов
        Brewery.ResetForNewGame();                  // T-228: сброс пивоварни
        NamedBlades.ResetForNewGame();              // T-229: сброс именных клинков
        Graves.ResetForNewGame();                   // T-230: сброс могил
        TrophyMuseum.ResetForNewGame();             // T-231: сброс музея
        Pottery.ResetForNewGame();                  // T-232: сброс гончарного дела
        Glassblowing.ResetForNewGame();             // T-233: сброс стеклодувного дела
        AnomalyMutation.ResetForNewGame();          // T-234: сброс мутации аномалий
        AcidRain.ResetForNewGame();                 // T-235: сброс кислотного дождя
        Exoskeleton.ResetForNewGame();              // T-236: сброс экзоскелета
        BlockpostCapture.ResetForNewGame();         // T-237: сброс блокпоста
        CursedArtifacts.ResetForNewGame();          // T-238: сброс артефактов
        ProximityMines.ResetForNewGame();           // T-239: сброс мин
        AnomalousFlora.ResetForNewGame();           // T-240: сброс аномальной флоры
        CourierIntercept.ResetForNewGame();         // T-241: сброс перехвата курьеров
        Canning.ResetForNewGame();                  // T-242: сброс консервирования
        Handcart.ResetForNewGame();                 // T-243: сброс тачки
        FoodPoisoning.ResetForNewGame();            // T-244: сброс отравления
        Firewood.ResetForNewGame();                 // T-245: сброс дров
        ColdStorage.ResetForNewGame();              // T-246: сброс погреба
        MudCamouflage.ResetForNewGame();            // T-247: сброс маскировки
        Candles.ResetForNewGame();                  // T-248: сброс свечей
        Safes.ResetForNewGame();                     // T-249: сброс сейфов
        UnderwaterCaves.ResetForNewGame();          // T-250: сброс ныряния
        Climbing.ResetForNewGame();                  // T-251: сброс скалолазания
        AncientDevices.ResetForNewGame();           // T-252: сброс древних устройств
        WeaponTechniques.ResetForNewGame();         // T-253: сброс приёмов оружия
        Dreams.ResetForNewGame();                   // T-254: сброс снов
        UseBasedSkills.ResetForNewGame();           // T-255: сброс навыков
        CaveDarkness.ResetForNewGame();             // T-256: сброс тьмы
        Bags.ResetForNewGame();                     // T-257: сброс сумок
        EscapedPods.ResetForNewGame();              // T-258: сброс капсул
        WagonUpgrade.ResetForNewGame();             // T-259: сброс повозок
        FactionDiplomacy.ResetForNewGame();         // T-260: сброс дипломатии
        Cartography.ResetForNewGame();              // T-261: сброс картографии
        Taxes.ResetForNewGame();                     // T-262: сброс налогов
        Wholesale.ResetForNewGame();                // T-263: сброс опта
        RoadsBridges.ResetForNewGame();            // T-264: сброс дорог
        WorkshopRobots.ResetForNewGame();          // T-265: сброс роботов
        CraftsOrders.ResetForNewGame();             // T-266: сброс ремёсел
        HonorCode.ResetForNewGame();                // T-267: сброс кодекса
        SecretSocieties.ResetForNewGame();         // T-268: сброс обществ
        Bards.ResetForNewGame();                   // T-269: сброс бардов
        Poisons.ResetForNewGame();                  // T-270: сброс ядов
        ThievesGuild.ResetForNewGame();            // T-271: сброс гильдии
        FugitiveHunt.ResetForNewGame();            // T-272: сброс охоты
        StreetVendors.ResetForNewGame();           // T-273: сброс торговцев
        BossPhases.ResetForNewGame();              // T-274: сброс фаз главарей
        CaptainGoals.ResetForNewGame();            // T-275: сброс целей капитанов
        StarvingSiege.ResetForNewGame();           // T-276: сброс блокады
        CursedBlades.ResetForNewGame();            // T-277: сброс проклятых клинков
        FactionMap.ResetForNewGame();              // T-278: сброс карты влияния
        HeroCaptivity.ResetForNewGame();           // T-279: сброс плена
        WarBeasts.ResetForNewGame();               // T-280: сброс боевых зверей
        CaptainDuel.ResetForNewGame();             // T-281: сброс дуэли
        StagecoachRobbery.ResetForNewGame();       // T-282: сброс дилижанса
        PhotoAlbum.ResetForNewGame();              // T-283: сброс альбома
        BankRobbery.ResetForNewGame();             // T-284: сброс ограбления банка
        RegionalWanted.ResetForNewGame();          // T-285: сброс розыска
        Appearance.ResetForNewGame();              // T-286: сброс внешности
        Newspapers.ResetForNewGame();              // T-287: сброс газет
        Masks.ResetForNewGame();                    // T-288: сброс масок
        HorseChase.ResetForNewGame();                // T-289: сброс погонь
        FishingBoat.ResetForNewGame();               // T-290: сброс рыбалки
        SnowBlindness.ResetForNewGame();             // T-291: сброс слепоты
        FireWithoutMatches.ResetForNewGame();         // T-292: сброс розжига
        ShelterRepair.ResetForNewGame();             // T-293: сброс убежища
        ClothesDrying.ResetForNewGame();            // T-294: сброс сушки одежды
        ThinIce.ResetForNewGame();                  // T-295: сброс тонкого льда
        Snowshoes.ResetForNewGame();                // T-296: сброс снегоступов
        TrackCovering.ResetForNewGame();            // T-297: сброс следов
        WeatherStations.ResetForNewGame();          // T-298: сброс метеостанций
        SnowShelter.ResetForNewGame();              // T-300: сброс иглу
        PredatorTracks.ResetForNewGame();           // T-096: сброс следов хищников
        FallInjuries.ResetForNewGame();             // T-097: сброс травм
        ImprovisedShelter.ResetForNewGame();        // T-098: сброс убежищ
        SignalSmoke.ResetForNewGame();              // T-099: сброс сигналов
        Wounds.EnsureTicker(gameObject);
        go.AddComponent<AutoPilot>(); // Y — автопилот-прокачка
        go.AddComponent<Ambience>();  // ветер, дрон и тревога рядом с врагом
        go.AddComponent<FootDust>();  // пыль из-под ног при беге
        go.AddComponent<InventoryUI>(); // Tab — RPG-инвентарь с иконками и drag & drop
        go.AddComponent<Minimap>();     // карта справа сверху (M — скрыть)
        go.AddComponent<BigMapUI>();     // N — большая карта мира
        go.AddComponent<CraftingUI>();   // K — крафт оружия, брони и бинтов
        go.AddComponent<BossBar>();      // полоса здоровья Стража руин
        go.AddComponent<BiomeNotice>();  // предупреждения при входе в опасный биом
        go.AddComponent<DialogueSystem>(); // E — разговор с NPC и поручения
        go.AddComponent<QuestEditor>();    // F2 — редактор квестов и диалогов
        go.AddComponent<Tutorial>();       // M28: пошаговое обучение в Долине новичка

        // Стартовый запас бинтов (сохранение ниже перезапишет инвентарь)
        Inventory.Add(Healing.BandageItem, 3, false);

        // Полоска здоровья игрока над головой (максимум растёт со статами).
        // Только на отдельном дочернем объекте: HealthBar — биллборд и в LateUpdate
        // поворачивает свой transform к камере, поэтому на корне героя ему не место
        // (иначе он разворачивал всего персонажа спиной к движению).
        var hbGo = new GameObject("HealthBar");
        hbGo.transform.SetParent(go.transform, false);
        var hb = hbGo.AddComponent<HealthBar>();
        hb.Init(100f, () => combat.Health, new Vector3(0f, 2.35f, 0f));
        hb.SetMaxProvider(() => combat.MaxHealth);

        // Небо с градиентом и облака
        go.AddComponent<SkyAndClouds>();
        return go;
    }

    /// <summary>Раскидывает стаю волков по карте (подальше от точки появления игрока).</summary>
    private void SpawnWolves()
    {
        float half = _world.WorldSize * 0.5f - 12f;
        int spawned = 0;
        for (int i = 0; i < wolfCount; i++)
        {
            // не спавним у точки появления игрока, в Долине новичка и на крутых склонах
            Vector3 pos = Vector3.zero;
            bool placed = false;
            for (int tries = 0; tries < 25; tries++)
            {
                pos = new Vector3(Random.Range(-half, half), 0f, Random.Range(-half, half));
                if (pos.magnitude < 25f) continue;
                if (BiomeMap.InStarterValley(pos.x, pos.z, 30f)) continue; // M28/M31: в Долине новичка и у её границы волков нет
                if (_world.GetSlope(pos.x, pos.z, 1f) > 0.8f) continue;
                placed = true;
                break;
            }
            if (!placed) continue;
            pos.y = _world.GetHeight(pos.x, pos.z);

            var go = new GameObject("Wolf");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * Random.Range(0.9f, 1.15f);
            go.AddComponent<Wolf>();
            spawned++;
        }
        Debug.Log($"[World] волков заспавнено: {spawned}");
    }

    /// <summary>Раскидывает бандитов по карте (уровни 1..10; первые трое гарантированно 1-го уровня).</summary>
    private void SpawnBandits()
    {
        float half = _world.WorldSize * 0.5f - 10f;
        int spawned = 0, lvl1 = 0;

        for (int i = 0; i < banditCount; i++)
        {
            // гарантия раннего прогресса: несколько бандитов 1-го уровня
            if (i < 3) Bandit.ForceNextLevel(1);

            Vector3 pos = Vector3.zero;
            bool placed = false;
            for (int tries = 0; tries < 25; tries++)
            {
                pos = new Vector3(Random.Range(-half, half), 0f, Random.Range(-half, half));
                if (pos.magnitude < 18f) continue; // не у точки появления игрока
                if (BiomeMap.InStarterValley(pos.x, pos.z, 30f)) continue; // M28/M31: в Долине новичка и у её границы бандитов нет
                if (_world.GetSlope(pos.x, pos.z, 1f) > 0.8f) continue;
                placed = true;
                break;
            }
            if (!placed) continue;
            pos.y = _world.GetHeight(pos.x, pos.z);

            var go = new GameObject("Bandit");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * Random.Range(0.95f, 1.1f);
            go.AddComponent<Bandit>();
            spawned++;
            if (go.GetComponent<Bandit>().Level == 1) lvl1++;
        }

        Debug.Log($"[World] бандитов заспавнено: {spawned} (1-го уровня: {lvl1})");
    }

    /// <summary>
    /// Бандитские лагеря: мир теперь бесконечный — лагеря раскинуты кольцом
    /// вокруг точки появления (M28: 190–320 м, за пределами безопасной Долины новичка).
    /// Вокруг каждого: 2-3 бандита + торговец с нейтральной охраной.
    /// </summary>
    private void SpawnCamps()
    {
        var centers = new List<Vector3>();
        const int campCount = 5;
        Trader.TraderType[] traderTypes =
        {
            Trader.TraderType.General, Trader.TraderType.Weapon,
            Trader.TraderType.Armor, Trader.TraderType.Food, Trader.TraderType.General,
        };
        // Фракционные лагеря (как Kenshi): каждый лагерь принадлежит своей фракции
        Faction[] campFactions = { Faction.Dustmen, Faction.Shek, Faction.Hivers, Faction.Dustmen, Faction.Shek };

        for (int i = 0; i < campCount; i++)
        {
            Vector3 center = Vector3.zero;
            bool found = false;
            for (int tries = 0; tries < 60 && !found; tries++)
            {
                // Кольцевое распределение: расстояние 190-320 м в случайном направлении
                // (M28: за безопасной зоной Долины новичка — лагеря и патрули её не задевают)
                float dist = Random.Range(190f, 320f);
                float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float x = Mathf.Cos(ang) * dist;
                float z = Mathf.Sin(ang) * dist;
                if (BiomeMap.InStarterValley(x, z, 45f)) continue;             // M28: только вне долины
                if (_world.GetSlope(x, z, 2f) > 0.55f) continue;              // не на крутом склоне
                if (_world.HeightSpread(x, z, 8f) > 1.8f) continue;           // M27: и не на косогоре под лагерь
                bool tooClose = false;
                foreach (var c in centers)
                    if ((c - new Vector3(x, 0f, z)).magnitude < 60f) { tooClose = true; break; }
                if (tooClose) continue;

                center = new Vector3(x, _world.MinHeightAround(x, z, 8f), z); // M27: лагерь садится по нижнему краю фундамента
                found = true;
            }
            if (!found) continue;
            centers.Add(center);

            int tier = Mathf.Clamp(i * 2, 0, 8);   // чем дальше по списку — тем сильнее лагерь
            Faction campFaction = campFactions[i % campFactions.Length];
            BanditCamp.Build(center, _world, tier, campFaction);

            int bandits = Random.Range(2, 4);
            for (int b = 0; b < bandits; b++)
            {
                float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float rad = Random.Range(3f, 10f);
                float px = center.x + Mathf.Cos(ang) * rad;
                float pz = center.z + Mathf.Sin(ang) * rad;

                var go = new GameObject("Bandit");
                go.transform.position = new Vector3(px, _world.GetHeight(px, pz), pz);
                go.transform.localScale = Vector3.one * Random.Range(0.95f, 1.1f);
                Bandit.ForceNextLevel(Mathf.Clamp(tier + Random.Range(0, 3), 1, 10));
                Bandit.ForceNextFaction(campFaction);   // бандиты лагеря — одной фракции
                go.AddComponent<Bandit>();
                go.GetComponent<Bandit>().SetHome(center, 14f);
            }

            // Торговец при лагере (F рядом — меню торговли); репутация его фракции влияет на цены
            var traderGo = new GameObject("Trader");
            traderGo.transform.position = center + Vector3.up * 0.1f;
            var trader = traderGo.AddComponent<Trader>();
            trader.Init(traderTypes[i % traderTypes.Length], campFaction);
            trader.SetCampTier(tier); // B-39: тир лагеря для редкого товара
        }

        Debug.Log($"[World] лагерей заспавнено: {centers.Count}");
    }

    /// <summary>
    /// Роботы в заброшенных руинах: город-призрак у старта заселён машинами.
    /// Уровень растёт к центру руин (край — 3-5, сердце — до 20).
    /// </summary>
    private void SpawnRuinsRobots()
    {
        const int count = 6;
        Vector3 home = new Vector3(BiomeMap.RuinsAnchor.x, _world.GetHeight(BiomeMap.RuinsAnchor.x, BiomeMap.RuinsAnchor.y),
                                   BiomeMap.RuinsAnchor.y);

        int spawned = 0;
        for (int i = 0; i < count; i++)
        {
            Vector3 pos = Vector3.zero;
            bool found = false;
            for (int tries = 0; tries < 40 && !found; tries++)
            {
                float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float rad = Mathf.Sqrt(Random.value) * BiomeMap.RuinsAnchorRadius;
                float x = BiomeMap.RuinsAnchor.x + Mathf.Cos(ang) * rad;
                float z = BiomeMap.RuinsAnchor.y + Mathf.Sin(ang) * rad;
                if (_world.BiomeAt(x, z) != Biome.Ruins) continue;
                if (_world.GetSlope(x, z, 1.5f) > 0.6f) continue;
                pos = new Vector3(x, _world.GetHeight(x, z), z);
                found = true;
            }
            if (!found) continue;

            var go = new GameObject("Robot");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * Random.Range(1f, 1.12f);
            Robot.ForceNextLevel(SpawnDirector.RobotLevelAt(pos));
            var robot = go.AddComponent<Robot>();
            robot.SetHome(home, 20f);
            spawned++;
        }

        Debug.Log($"[World] роботов в заброшенных руинах: {spawned} (город-призрак @ {BiomeMap.RuinsAnchor.x:0},{BiomeMap.RuinsAnchor.y:0})");

        // Страж руин: босс-титан 20-го уровня на площади у башни
        float bx = BiomeMap.RuinsAnchor.x + 5.5f;
        float bz = BiomeMap.RuinsAnchor.y + 2.5f;
        var bossGo = new GameObject("RobotBoss");
        bossGo.transform.position = new Vector3(bx, _world.GetHeight(bx, bz), bz);
        Robot.ForceNextLevel(20);
        Robot.ForceNextBoss();
        var boss = bossGo.AddComponent<Robot>();
        boss.SetHome(home, 26f);

        int scouts = 0, soldiers = 0, titans = 0;
        foreach (var r in FindObjectsOfType<Robot>())
        {
            if (r.Kind == Robot.RobotKind.Scout) scouts++;
            else if (r.Kind == Robot.RobotKind.Titan) titans++;
            else soldiers++;
        }
        Debug.Log($"[World] стражи руин: скаутов {scouts}, стражей {soldiers}, титанов {titans}, босс 20 ур. HP {boss.Health:0}");
    }

    private GameObject SpawnCameraRig()
    {
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";

        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.70f, 0.62f, 0.48f);   // пыльный горизонт
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 600f;
        cam.allowHDR = true;
        cam.allowMSAA = true;
        cam.depthTextureMode |= DepthTextureMode.Depth; // M37: глубина для воды и SSAO
        Settings.Load();
        cam.fieldOfView = Settings.FieldOfView;

        camGo.AddComponent<PostFX>();
        camGo.AddComponent<ThirdPersonCamera>();
        camGo.AddComponent<AudioListener>();
        return camGo;
    }
}