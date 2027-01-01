using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// M39: бот-игрок для автоматического тестирования игры «игрой».
/// Включается флагами -playtestbot (или -playbot), длительность -playbotseconds N (по умолчанию 45).
/// Бот сам играет: идёт/бежит по точкам, прыгает, уклоняется, ест, сражается со слабым
/// противником, лечится бинтом и исследует долину, а параллельно следит за инвариантами:
/// исключения в логе, NaN/провал под землю, зависание, FPS и долгие кадры, game over,
/// целостность мира/камеры. В конце пишет отчёт в Build/Logs/playbot_report.txt и
/// завершает процесс с кодом 0 (ok) или 2 (fail); в логе — строки [PlayBot].
/// </summary>
public class PlaytestBot : MonoBehaviour
{
    public const string ReportName = "playbot_report.txt";

    private float _duration = 45f;
    private float _elapsed;
    private bool _finished;

    private Transform _player;
    private PlayerController _move;
    private SwordCombat _combat;
    private Healing _healing;
    private WorldGenerator _world;

    // Команды движения/взгляда для Update (их выставляет сценарий)
    private Vector3 _cmdMove;
    private bool _cmdRun;
    private Transform _cmdFace;

    // Мониторинг
    private int _errors;
    private string _firstError = "";
    private int _frames;
    private double _frameTimeSum;
    private float _maxFrameMs;
    private int _longFrames;
    private int _nanPositions;
    private int _fallUnderTerrain;
    private int _stuckEvents;
    private float _stuckTimer;
    private int _knockouts;
    private bool _wasDowned;
    private bool _sawGameOver;
    private bool _cameraOk;
    private bool _worldOk;
    private bool _playerOk;
    private Vector3 _lastPos;
    private float _traveled;

    // Метрики сценария
    private int _jumpsStart, _dodgesStart, _hitsStart, _bandagesStart;
    private bool _didJump, _didDodge, _didEat, _didAttack, _didHeal;
    private bool _ateOk = true;
    private float _hungerBeforeEat, _hungerAfterEat;
    private int _waypointsReached, _waypointsAttempts;
    private bool _combatSpawned, _combatHit, _combatDamaged, _combatKilled;
    private float _enemyHpStart, _enemyHpEnd;
    private float _hpBeforeCombat, _hpBeforeHeal, _hpAfterHeal;
    private bool _healedOk = true;
    private Vector3 _startPos;

    private struct CheckLine
    {
        public string name;
        public bool ok;
        public string info;
    }
    private readonly List<CheckLine> _checks = new List<CheckLine>();

    private void Awake()
    {
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length; i++)
        {
            if ((args[i] == "-playbotseconds" || args[i] == "-botseconds") && i + 1 < args.Length)
                float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out _duration);
            else if (args[i].StartsWith("-playbotseconds="))
                float.TryParse(args[i].Substring("-playbotseconds=".Length), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out _duration);
        }
        _duration = Mathf.Clamp(_duration, 12f, 900f);
        Application.logMessageReceived += OnLog;
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= OnLog;
    }

    private void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        {
            _errors++;
            if (string.IsNullOrEmpty(_firstError))
                _firstError = condition == null ? "" : condition.Replace('\n', ' ');
        }
    }

    private void Start()
    {
        StartCoroutine(RunScenario());
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt > 0f)
        {
            _frames++;
            _frameTimeSum += dt;
            float ms = dt * 1000f;
            if (ms > _maxFrameMs) _maxFrameMs = ms;
            if (dt > 0.5f) _longFrames++;
        }
        if (!_finished) _elapsed += dt;

        if (_player == null) return;

        Vector3 pos = _player.position;
        if (float.IsNaN(pos.x) || float.IsNaN(pos.y) || float.IsNaN(pos.z))
        {
            _nanPositions++;
            return;
        }

        if (!_finished)
        {
            _traveled += Vector3.Distance(new Vector3(pos.x, 0f, pos.z), new Vector3(_lastPos.x, 0f, _lastPos.z));
            _lastPos = pos;
        }

        if (_world != null)
        {
            float ground = _world.GetHeight(pos.x, pos.z);
            float waterDepth = _world.WaterDepthAt(pos.x, pos.z);
            if (pos.y < ground - 1.5f && waterDepth < 0.4f) _fallUnderTerrain++;
        }

        if (ControlsHint.IsGameOver) { _sawGameOver = true; _cmdMove = Vector3.zero; }

        if (Knockout.IsDowned)
        {
            if (!_wasDowned) { _wasDowned = true; _knockouts++; }
            _cmdMove = Vector3.zero;
            if (_move != null) _move.ClearExternalInput();
            return;
        }
        _wasDowned = false;

        if (_move != null)
        {
            if (_cmdMove.sqrMagnitude > 0.001f)
            {
                _move.SetExternalInput(_cmdMove, _cmdRun);
                // Зависание: идём, но фактически не двигаемся
                if (_move.LastSpeed < 0.2f && !PlayerController.Swimming)
                {
                    _stuckTimer += dt;
                    if (_stuckTimer > 2.2f)
                    {
                        _stuckTimer = 0f;
                        _stuckEvents++;
                        _move.RequestJump();
                    }
                }
                else _stuckTimer = 0f;
            }
            else
            {
                _move.ClearExternalInput();
                _stuckTimer = 0f;
            }
            if (_cmdFace != null) _move.FaceTowards(_cmdFace.position);
        }
    }

    private IEnumerator RunScenario()
    {
        // Ждём, пока мир и герой появятся (до 12 с)
        float wait = 0f;
        while (wait < 12f && (GameObject.Find("Player") == null || WorldGenerator.Instance == null ||
                              WorldGenerator.Instance.ChunkCount <= 0))
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }

        var playerGo = GameObject.Find("Player");
        _player = playerGo != null ? playerGo.transform : null;
        _world = WorldGenerator.Instance;
        if (_player != null)
        {
            _move = _player.GetComponent<PlayerController>();
            _combat = _player.GetComponent<SwordCombat>();
            _healing = _player.GetComponent<Healing>();
            var ap = _player.GetComponent<AutoPilot>();
            if (ap != null) ap.enabled = false; // бот управляет героем сам
        }
        _lastPos = _player != null ? _player.position : Vector3.zero;
        _startPos = _lastPos;

        if (_player == null || _world == null || _move == null || _combat == null)
        {
            Finish("нет Player/WorldGenerator/PlayerController/SwordCombat");
            yield break;
        }

        var cam = Camera.main;
        _cameraOk = cam != null && !float.IsNaN(cam.transform.position.x);
        _worldOk = _world.ChunkCount > 0 && GameShaders.Diffuse != null;
        _playerOk = _move != null && _combat != null && _combat.MaxHealth > 1f && _combat.Health > 0f;
        Debug.Log($"[PlayBot] старт: длительность={_duration:0} с, мир чанков={_world.ChunkCount}, камера={(cam != null ? "да" : "нет")}");

        yield return WaitReal(1.5f); // мир и физика устаканиваются

        _jumpsStart = PlayerController.Jumps;
        _dodgesStart = PlayerController.Dodges;
        _hitsStart = SwordCombat.HitsLanded;
        _bandagesStart = Healing.BandagesUsed;

        // --- A. Еда (B): съесть паёк и проверить рост сытости ---
        int foodCount = Inventory.Get(Hunger.DriedMeat) + Inventory.Get(Hunger.Bread);
        if (Hunger.Instance != null && foodCount > 0 && Hunger.Value < Hunger.Max - 3f)
        {
            _hungerBeforeEat = Hunger.Value;
            _didEat = Hunger.Instance.TryEat(true);
            _hungerAfterEat = Hunger.Value;
            _ateOk = _didEat && _hungerAfterEat > _hungerBeforeEat + 5f;
            yield return null;
            Debug.Log($"[PlayBot] шаг: еда — съедено={(_didEat ? "да" : "нет")}, сытость {_hungerBeforeEat:0}->{_hungerAfterEat:0}");
        }

        // --- B. Передвижение: 3 точки, бег, прыжок, уклонение ---
        float[] angles = { 35f, 160f, 285f };
        for (int i = 0; i < angles.Length && _elapsed < _duration - 4f && !_sawGameOver; i++)
        {
            Vector3 wp = PickWaypoint(angles[i], 18f + i * 3f);
            _waypointsAttempts++;
            float t = 0f;
            while (t < 7f && !_sawGameOver && !Knockout.IsDowned)
            {
                Vector3 flat = wp - _player.position;
                flat.y = 0f;
                float dist = flat.magnitude;
                if (dist < 2.4f) { _waypointsReached++; break; }
                _cmdMove = flat.normalized;
                _cmdRun = dist > 5f;
                if (i == 0 && !_didJump && t > 1.2f) { _didJump = true; _move.RequestJump(); }
                if (i == 1 && !_didDodge && t > 1.5f) { _didDodge = true; _move.RequestDodge(); }
                t += Time.deltaTime;
                yield return null;
            }
            _cmdMove = Vector3.zero;
            _cmdRun = false;
            yield return WaitReal(0.35f);
        }
        bool jumpOk = !_didJump || PlayerController.Jumps > _jumpsStart;
        bool dodgeOk = !_didDodge || PlayerController.Dodges > _dodgesStart;
        Debug.Log($"[PlayBot] шаг: движение — пройдено={_traveled:0.0} м, точек={_waypointsReached}/{_waypointsAttempts}, прыжок={(jumpOk ? "ок" : "нет")}, уклонение={(dodgeOk ? "ок" : "нет")}");

        // --- C. Бой: слабый враждебный бандит в 6 м, атаки, урон, лечение ---
        _hpBeforeCombat = _combat.Health;
        Vector3 spawnPos = PickLandPoint(6f);
        Bandit enemy = SpawnTestBandit(spawnPos);
        _combatSpawned = enemy != null;
        if (enemy != null)
        {
            _enemyHpStart = enemy.Health;
            _enemyHpEnd = _enemyHpStart;
            float t = 0f;
            int attackTries = 0;
            while (t < 13f && enemy != null && !enemy.IsDead && !_sawGameOver && !Knockout.IsDowned)
            {
                Vector3 to = enemy.transform.position - _player.position;
                to.y = 0f;
                float d = to.magnitude;
                if (d > Mathf.Max(1.4f, _combat.AttackRange * 0.75f))
                {
                    _cmdFace = null;
                    _cmdMove = to.sqrMagnitude > 0.001f ? to.normalized : Vector3.forward;
                    _cmdRun = d > 2.2f;
                }
                else
                {
                    _cmdMove = Vector3.zero;
                    _cmdRun = false;
                    _cmdFace = enemy.transform;
                    if (t > 0.1f)
                    {
                        attackTries++;
                        if (_combat.TryAttack(false)) _didAttack = true;
                    }
                }
                if (_combat.Health / Mathf.Max(1f, _combat.MaxHealth) < 0.35f &&
                    _healing != null && Inventory.Get(Healing.BandageItem) > 0 && _healing.CanStart())
                {
                    _hpBeforeHeal = _combat.Health;
                    if (_healing.TryStart(true)) _didHeal = true;
                }
                if (SwordCombat.HitsLanded > _hitsStart) _combatHit = true;
                if (_combat.Health < _hpBeforeCombat) _combatDamaged = true;
                t += Time.deltaTime;
                yield return null;
            }
            _cmdMove = Vector3.zero;
            _cmdRun = false;
            _cmdFace = null;
            if (enemy != null)
            {
                _enemyHpEnd = enemy.IsDead ? 0f : enemy.Health;
                _combatKilled = enemy.IsDead;
                if (!enemy.IsDead) Destroy(enemy.gameObject); // убрать тестового врага, если не добит
            }
            yield return WaitReal(0.5f);
            Debug.Log($"[PlayBot] шаг: бой — враг={( _combatSpawned ? "да" : "нет")}, атак={attackTries}, попаданий={SwordCombat.HitsLanded - _hitsStart}, hp врага {_enemyHpStart:0}->{_enemyHpEnd:0}, убит={(_combatKilled ? "да" : "нет")}, hp героя {_hpBeforeCombat:0}->{_combat.Health:0}");
        }

        // --- D. Лечение бинтом (H) ---
        if (_combat.Health < _combat.MaxHealth - 1f && Inventory.Get(Healing.BandageItem) > 0 && _healing != null)
        {
            if (!_healing.IsChanneling && _healing.CanStart())
            {
                _hpBeforeHeal = _combat.Health;
                if (_healing.TryStart(true)) _didHeal = true;
            }
            float t = 0f;
            while (t < 8f && _healing.IsChanneling && !_sawGameOver) { t += Time.deltaTime; yield return null; }
            yield return null;
            _hpAfterHeal = _combat.Health;
            if (_didHeal)
                _healedOk = _hpAfterHeal > _hpBeforeHeal - 0.01f || Healing.BandagesUsed > _bandagesStart;
            Debug.Log($"[PlayBot] шаг: лечение — бинт={(_didHeal ? "да" : "нет")}, hp {_hpBeforeHeal:0}->{_hpAfterHeal:0}, использовано={Healing.BandagesUsed - _bandagesStart}");
        }

        // --- E. Свободная игра до конца бюджета времени: гуляем по долине ---
        float angle = 35f;
        while (_elapsed < _duration - 1.5f && !_sawGameOver)
        {
            if (!_ateOk && _elapsed > 4f) break;
            // Остаёмся в безопасности Долины новичка, чтобы бот проверял игру, а не умирал от случайной стаи
            angle = (angle + 97f) % 360f;
            float dist = Vector3.Distance(new Vector3(_player.position.x, 0f, _player.position.z), Vector3.zero);
            Vector3 wp = dist > 115f ? new Vector3(0f, 0f, 0f) : PickWaypoint(angle, 16f + (angle % 11f));
            float t = 0f;
            while (t < 6f && _elapsed < _duration - 1.5f && !_sawGameOver && !Knockout.IsDowned)
            {
                Vector3 flat = wp - _player.position;
                flat.y = 0f;
                if (flat.magnitude < 2.5f) break;
                _cmdMove = flat.normalized;
                _cmdRun = true;
                if (Random.value < 0.002f) _move.RequestJump();
                t += Time.deltaTime;
                yield return null;
            }
            _cmdMove = Vector3.zero;
            _cmdRun = false;
            yield return null;
        }
        _cmdMove = Vector3.zero;
        _cmdRun = false;

        Finish(null);
    }

    /// <summary>Ожидание реального времени (не зависит от паузы).</summary>
    private IEnumerator WaitReal(float seconds)
    {
        float t = 0f;
        while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
    }

    private Vector3 PickWaypoint(float angleDeg, float distance)
    {
        float a = angleDeg * Mathf.Deg2Rad;
        Vector3 basePos = new Vector3(_player.position.x, 0f, _player.position.z);
        Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
        for (int i = 0; i < 12; i++)
        {
            float shift = (i % 2 == 0 ? 1f : -1f) * (i / 2) * 22f;
            Vector3 d = Quaternion.Euler(0f, shift, 0f) * dir;
            Vector3 p = basePos + d * distance;
            if (_world.WaterDepthAt(p.x, p.z) > 0.25f) continue;
            if (_world.GetSlope(p.x, p.z, 1.5f) > 1.1f) continue;
            p.y = _world.GetHeight(p.x, p.z);
            return p;
        }
        Vector3 fallback = basePos + dir * distance;
        fallback.y = _world.GetHeight(fallback.x, fallback.z);
        return fallback;
    }

    private Vector3 PickLandPoint(float distance)
    {
        Vector3 basePos = _player.position;
        for (int i = 0; i < 12; i++)
        {
            float a = (i * 30f + 15f) * Mathf.Deg2Rad;
            Vector3 p = basePos + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * distance;
            if (_world.WaterDepthAt(p.x, p.z) > 0.25f) continue;
            if (_world.GetSlope(p.x, p.z, 1.2f) > 1.0f) continue;
            p.y = _world.GetHeight(p.x, p.z) + 0.08f;
            return p;
        }
        Vector3 f = basePos + _player.forward * distance;
        f.y = _world.GetHeight(f.x, f.z) + 0.08f;
        return f;
    }

    private Bandit SpawnTestBandit(Vector3 pos)
    {
        var go = new GameObject("PlayBotBandit");
        go.transform.position = pos;
        Bandit.ForceNextFaction(Faction.Dustmen);
        Bandit.ForceNextLevel(1);
        var b = go.AddComponent<Bandit>();
        if (b == null) return null;
        b.SetHostile(true);
        b.SetHome(pos, 14f);
        return b;
    }

    private void Finish(string fatal)
    {
        if (_finished) return;
        _finished = true;
        _cmdMove = Vector3.zero;
        _cmdFace = null;
        if (_move != null) _move.ClearExternalInput();

        float avgFps = _frameTimeSum > 0.001 ? (float)(_frames / _frameTimeSum) : 0f;
        bool movementOk = _traveled >= 8f && (_waypointsReached >= 1 || _traveled >= 14f);
        bool jumpOk = !_didJump || PlayerController.Jumps > _jumpsStart;
        bool dodgeOk = !_didDodge || PlayerController.Dodges > _dodgesStart;
        bool attackOk = _combatSpawned && _didAttack && (_combatHit || SwordCombat.HitsLanded > _hitsStart) &&
                        (_enemyHpEnd < _enemyHpStart || _combatKilled);
        bool eatOk = _ateOk;
        bool healOk = _healedOk;
        bool fpsOk = _frames < 10 || (avgFps >= 12f && _longFrames <= 12);
        bool errorsOk = _errors == 0;
        bool aliveOk = !_sawGameOver && _nanPositions == 0 && _fallUnderTerrain == 0 && _combat != null && _combat.Health > 0f;
        bool ok = fatal == null && _worldOk && _cameraOk && _playerOk && movementOk && jumpOk && dodgeOk &&
                  attackOk && eatOk && healOk && fpsOk && errorsOk && aliveOk && _stuckEvents <= 3;

        _checks.Clear();
        _checks.Add(new CheckLine { name = "мир_и_камера", ok = _worldOk && _cameraOk, info = $"чанков={( _world != null ? _world.ChunkCount : 0)}" });
        _checks.Add(new CheckLine { name = "игрок", ok = _playerOk && aliveOk, info = $"hp={( _combat != null ? _combat.Health : 0f):0}/{( _combat != null ? _combat.MaxHealth : 0f):0}, NaN={_nanPositions}, под_землёй={_fallUnderTerrain}, gameover={_sawGameOver}" });
        _checks.Add(new CheckLine { name = "движение", ok = movementOk, info = $"пройдено={_traveled:0.0} м, точек={_waypointsReached}/{_waypointsAttempts}, зависаний={_stuckEvents}" });
        _checks.Add(new CheckLine { name = "прыжок", ok = jumpOk, info = $"прыжков={PlayerController.Jumps - _jumpsStart}" });
        _checks.Add(new CheckLine { name = "уклонение", ok = dodgeOk, info = $"уклонений={PlayerController.Dodges - _dodgesStart}" });
        _checks.Add(new CheckLine { name = "бой", ok = attackOk, info = $"враг={( _combatSpawned ? "да" : "нет")}, попаданий={SwordCombat.HitsLanded - _hitsStart}, hp врага {_enemyHpStart:0}->{_enemyHpEnd:0}, убит={_combatKilled}" });
        _checks.Add(new CheckLine { name = "еда", ok = eatOk, info = $"съедено={_didEat}, сытость {_hungerBeforeEat:0}->{_hungerAfterEat:0}" });
        _checks.Add(new CheckLine { name = "лечение", ok = healOk, info = $"бинт={_didHeal}, бинтов_использовано={Healing.BandagesUsed - _bandagesStart}" });
        _checks.Add(new CheckLine { name = "производительность", ok = fpsOk, info = $"fps={avgFps:0.0}, макс_кадр={_maxFrameMs:0} мс, долгих_кадров={_longFrames}" });
        _checks.Add(new CheckLine { name = "исключения", ok = errorsOk, info = $"ошибок={_errors}{(string.IsNullOrEmpty(_firstError) ? "" : ", первая: " + _firstError)}" });
        if (fatal != null) _checks.Add(new CheckLine { name = "фатально", ok = false, info = fatal });

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("PlaytestBot report");
        sb.AppendLine($"ok={ok}");
        sb.AppendLine($"duration={_duration:0}s elapsed={_elapsed:0.0}s frames={_frames}");
        sb.AppendLine($"avg_fps={avgFps:0.0} max_frame_ms={_maxFrameMs:0} long_frames={_longFrames}");
        sb.AppendLine($"traveled_m={_traveled:0.0} waypoints={_waypointsReached}/{_waypointsAttempts} stuck_events={_stuckEvents} knockouts={_knockouts}");
        sb.AppendLine($"jumps={PlayerController.Jumps - _jumpsStart} dodges={PlayerController.Dodges - _dodgesStart} hits={SwordCombat.HitsLanded - _hitsStart} bandages={Healing.BandagesUsed - _bandagesStart}");
        sb.AppendLine($"enemy_spawned={_combatSpawned} enemy_hp={_enemyHpStart:0}->{_enemyHpEnd:0} killed={_combatKilled} damaged={_combatDamaged}");
        sb.AppendLine($"hunger={_hungerBeforeEat:0}->{_hungerAfterEat:0} final_hp={(_combat != null ? _combat.Health : 0f):0} final_hunger={Hunger.Value:0} chunks={(_world != null ? _world.ChunkCount : 0)}");
        sb.AppendLine($"errors={_errors} first_error={_firstError}");
        sb.AppendLine("checks:");
        foreach (var c in _checks)
            sb.AppendLine($"  [{(c.ok ? "PASS" : "FAIL")}] {c.name}: {c.info}");

        try
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, ReportName), sb.ToString());
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[PlayBot] не удалось записать отчёт: {e.Message}");
        }

        Debug.Log($"[PlayBot] метрики: fps={avgFps:0.0}, макс_кадр={_maxFrameMs:0} мс, долгих_кадров={_longFrames}, пройдено={_traveled:0.0} м, точек={_waypointsReached}/{_waypointsAttempts}, прыжков={PlayerController.Jumps - _jumpsStart}, уклонений={PlayerController.Dodges - _dodgesStart}, попаданий={SwordCombat.HitsLanded - _hitsStart}, ошибок={_errors}, зависаний={_stuckEvents}, нокаутов={_knockouts}");
        foreach (var c in _checks)
            Debug.Log($"[PlayBot] {(c.ok ? "PASS" : "FAIL")} {c.name}: {c.info}");
        Debug.Log($"[PlayBot] итог: ok={ok}");

        StartCoroutine(QuitSoon(ok));
    }

    private IEnumerator QuitSoon(bool ok)
    {
        yield return WaitReal(0.5f);
        Application.Quit(ok ? 0 : 2);
    }
}
