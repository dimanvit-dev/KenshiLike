using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Точка входа: собирает весь мир, игрока и камеру целиком из кода.
/// Сцена намеренно пустая — всё создаётся в Awake.
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    private WorldGenerator _world;

    [SerializeField] private int wolfCount = 20;
    [SerializeField] private int banditCount = 12;   // одинокие бродяги; основные силы — в лагерях и у директора спавна

    private void Awake()
    {
        GameAudio.EnsureInit();

        // Новая игра: снаряжение и статы по умолчанию; сохранение ниже их перезапишет
        Equipment.EnsureDefaults();
        Stats.ResetForNewGame();

        SetupLighting();

        var worldGo = new GameObject("World");
        _world = worldGo.AddComponent<WorldGenerator>();

        // Трава: отдельный компонент на том же объекте мира
        var grassGo = new GameObject("GrassRoot");
        grassGo.AddComponent<GrassScatter>().Init(_world);

        var camGo = SpawnCameraRig();

        var player = SpawnPlayer();
        camGo.GetComponent<ThirdPersonCamera>().Target = player.transform;

        SpawnWolves();
        SpawnBandits();
        SpawnCamps();

        // Директор населения: подсеивает новые группы и стычки фракций за пределами видимости
        var director = new GameObject("SpawnDirector").AddComponent<SpawnDirector>();
        director.Init(_world);

        // Загружаем сохранение, если оно есть (F5/F9 — вручную)
        if (SaveSystem.Load())
            ControlsHint.Notice("Сохранение загружено (F5 — сохранить)");

        gameObject.AddComponent<ControlsHint>();

        InvokeRepeating(nameof(Diagnose), 1.5f, 15f);
        InvokeRepeating(nameof(AutoSave), 120f, 120f);
    }

    /// <summary>Автосохранение раз в две минуты: прогресс не теряется при закрытии игры.</summary>
    private void AutoSave()
    {
        if (ControlsHint.IsGameOver) return;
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
              $"бинтов={Inventory.Get(Healing.BandageItem)}, уровень={GameProgress.PlayerLevel}, убито={GameProgress.BanditsKilled}, " +
              $"волков убито={Wolf.KillCount}, попаданий={SwordCombat.HitsLanded}, " +
              $"ударов={SwordCombat.Attacks} (в дистанции {SwordCombat.EnemiesInRange}, в конусе {SwordCombat.EnemiesInCone}), " +
              $"тревога={Ambience.ThreatLevel:0.00}, " +
              $"отмены_поворота_камерой={PlayerController.CameraFacingOverrides}, " +
              $"авто={(AutoPilot.Active ? "вкл: " + AutoPilot.Goal : "выкл")}"
            : "игрок без SwordCombat";

        Debug.Log($"[DIAG] MeshRenderer={renderers.Length}, валидных материалов={valid}, " +
                  $"бандитов={FindObjectsOfType<Bandit>().Length} (мертвых={deadBandits}, живых={SpawnDirector.AliveBandits()}), " +
                  $"волков={FindObjectsOfType<Wolf>().Length} (мертвых={deadWolves}, живых={SpawnDirector.AliveWolves()}), " +
                  $"стычек={SpawnDirector.ActiveSkirmishes()}, " +
                  $"шейдер={(GameShaders.Diffuse != null ? "OK" : "NULL")}, " +
                  $"player={(player != null ? player.transform.position.ToString() : "нет")}, " +
                  $"camera={(cam != null ? cam.transform.position.ToString() : "нет")}, " +
                  $"groundAtSpawn={groundAtSpawn:F2}, nearestWolf={nearestWolf:F1}m, {loadout}");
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
        light.color = new Color(1f, 0.93f, 0.80f);   // тёплое пыльное солнце

        // Пыльная дымка пустоши: тёплый туман, чуть ближе — атмосфера Kenshi
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.70f, 0.62f, 0.48f);
        RenderSettings.fogStartDistance = 40f;
        RenderSettings.fogEndDistance = 210f;

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.52f, 0.48f, 0.42f);
    }

    private GameObject SpawnPlayer()
    {
        // Корень игрока пустой: визуал (самурай) строит компонент Samurai
        var go = new GameObject("Player");
        go.transform.position = new Vector3(0f, _world.GetHeight(0f, 0f) + 1.2f, 0f);

        go.AddComponent<CharacterController>();
        go.AddComponent<PlayerController>();
        go.AddComponent<Samurai>();
        var combat = go.AddComponent<SwordCombat>();
        go.AddComponent<Healing>();   // H — перевязка бинтом
        go.AddComponent<AutoPilot>(); // Y — автопилот-прокачка
        go.AddComponent<Ambience>();  // ветер, дрон и тревога рядом с врагом
        go.AddComponent<FootDust>();  // пыль из-под ног при беге

        // Стартовый запас бинтов (сохранение ниже перезапишет инвентарь)
        Inventory.Add(Healing.BandageItem, 3, false);

        // Полоска здоровья игрока над головой (максимум растёт со статами)
        var hb = go.AddComponent<HealthBar>();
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
            Vector3 pos = new Vector3(Random.Range(-half, half), 0f, Random.Range(-half, half));
            // не спавним у точки появления игрока и на крутых склонах
            for (int tries = 0; tries < 25; tries++)
            {
                pos = new Vector3(Random.Range(-half, half), 0f, Random.Range(-half, half));
                if (pos.magnitude < 25f) continue;
                if (_world.GetSlope(pos.x, pos.z, 1f) > 0.8f) continue;
                break;
            }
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
            for (int tries = 0; tries < 25; tries++)
            {
                pos = new Vector3(Random.Range(-half, half), 0f, Random.Range(-half, half));
                if (pos.magnitude < 18f) continue; // не у точки появления игрока
                if (_world.GetSlope(pos.x, pos.z, 1f) > 0.8f) continue;
                break;
            }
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
    /// Бандитские лагеря: 5 точек, rejection-сэмплинг (не у спавна, не на склонах,
    /// далеко друг от друга). Вокруг каждого — 3-5 бандитов с привязкой к центру лагеря.
    /// </summary>
    private void SpawnCamps()
    {
        float half = _world.WorldSize * 0.5f - 20f;
        var centers = new List<Vector3>();
        const int campCount = 5;

        for (int i = 0; i < campCount; i++)
        {
            Vector3 center = Vector3.zero;
            bool found = false;
            for (int tries = 0; tries < 60 && !found; tries++)
            {
                float x = Random.Range(-half, half);
                float z = Random.Range(-half, half);
                if (new Vector2(x, z).magnitude < 45f) continue;              // не у точки появления
                if (_world.GetSlope(x, z, 2f) > 0.55f) continue;              // не на крутом склоне
                bool tooClose = false;
                foreach (var c in centers)
                    if ((c - new Vector3(x, 0f, z)).magnitude < 70f) { tooClose = true; break; }
                if (tooClose) continue;

                center = new Vector3(x, _world.GetHeight(x, z), z);
                found = true;
            }
            if (!found) continue;
            centers.Add(center);

            int tier = Mathf.Clamp(i * 2, 0, 8);   // чем дальше по списку — тем сильнее лагерь
            BanditCamp.Build(center, _world, tier);

            int bandits = Random.Range(3, 6);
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
                go.AddComponent<Bandit>();
                go.GetComponent<Bandit>().SetHome(center, 14f);
            }
        }

        Debug.Log($"[World] лагерей заспавнено: {centers.Count}");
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
        cam.fieldOfView = 60f;

        camGo.AddComponent<ThirdPersonCamera>();
        camGo.AddComponent<AudioListener>();
        return camGo;
    }
}