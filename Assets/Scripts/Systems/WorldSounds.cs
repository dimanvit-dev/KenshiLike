using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B-71: публичный API (спецификация): WorldSounds.Ensure() создаёт WorldSoundsManager.
/// Фасад над менеджером — чтобы вызов в GameBootstrap читался как у других систем (Forage.Ensure и т.п.).
/// </summary>
public static class WorldSounds
{
    public static void Ensure() { WorldSoundsManager.Ensure(); }
}

/// <summary>
/// B-71: звуки мира вокруг игрока — костры, наковальни/верстаки, добыча, стрелы.
/// Атмосферные 3D-звуки через GameAudio.PlayAt с бюджетом (≤1 звук за 0.4 с, ≤3/с);
/// не играют при открытом меню или Game Over. Случайные задержки — локальный System.Random,
/// чтобы не сдвигать детерминированный поток UnityEngine.Random и -selftests.
/// </summary>
public class WorldSoundsManager : MonoBehaviour
{
    private static WorldSoundsManager _instance;

    /// <summary>Создаёт синглтон-менеджер (вызывается из GameBootstrap.Awake).</summary>
    public static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("WorldSoundsManager");
        _instance = go.AddComponent<WorldSoundsManager>();
    }

    // Локальный ГСЧ — не сдвигает UnityEngine.Random (детерминизм мира и -selftests)
    private static readonly System.Random Rng = new System.Random();

    private float _nextFireSound;      // время следующего потрескивания костра
    private float _nextAnvilSound;     // время следующего перестука наковальни
    private float _lastSoundTime = -999f;   // время последнего звука WorldSounds (бюджет)
    private int _soundCountThisSecond;       // счётчик звуков за текущую секунду
    private float _secondTimer;              // накопитель для счётчика "звуків в секунду"

    private void Update()
    {
        // Бюджет: не играть при меню или Game Over
        if (MainMenu.IsOpen || ControlsHint.IsGameOver) return;

        // Счётчик звуков в секунду (сброс раз в секунду)
        _secondTimer += Time.deltaTime;
        if (_secondTimer >= 1f)
        {
            _secondTimer = 0f;
            _soundCountThisSecond = 0;
        }

        // Опрос раз в 0.4 с (дешевле, чем каждый кадр)
        if (Time.time < _nextFireSound && Time.time < _nextAnvilSound) return;

        var player = GameObject.Find("Player");
        if (player == null) return;
        var heroPos = player.transform.position;

        // 1. Костёр: треск ближайшего огня ≤14 м, раз в 1.2–2.0 с
        if (Time.time >= _nextFireSound)
        {
            _nextFireSound = Time.time + NextDelay(1.2f, 2.0f);
            if (CanPlaySound() && Torch.TryGetNearestFire(heroPos, out Vector3 fire, out float fireDist) && fireDist <= 14f)
            {
                PlayWorldSound(fire, GameAudio.Fire, 0.32f, NextPitch(0.9f, 1.1f));
            }
        }

        // 2. Наковальня/верстак: тихий перестук ≤6 м при ThreatLevel < 0.5, раз в 3–5 с
        if (Time.time >= _nextAnvilSound)
        {
            _nextAnvilSound = Time.time + NextDelay(3f, 5f);
            if (CanPlaySound() && Ambience.ThreatLevel < 0.5f)
            {
                // только одна ближайшая станция (не все сразу)
                CraftingStation nearest = CraftingStation.Nearest(heroPos, 6f);
                if (nearest != null)
                {
                    PlayWorldSound(nearest.transform.position, GameAudio.Hit, 0.12f, NextPitch(1.4f, 1.7f));
                }
            }
        }
    }

    /// <summary>Бюджет: ≤1 звук за 0.4 с и ≤3 в секунду.</summary>
    private bool CanPlaySound()
    {
        if (Time.time - _lastSoundTime < 0.4f) return false;
        if (_soundCountThisSecond >= 3) return false;
        return true;
    }

    /// <summary>Проиграть звук мира (с учётом бюджета).</summary>
    private void PlayWorldSound(Vector3 pos, AudioClip clip, float volume, float pitch)
    {
        if (!CanPlaySound()) return;
        GameAudio.PlayAt(pos, clip, volume, pitch);
        _lastSoundTime = Time.time;
        _soundCountThisSecond++;
    }

    // ---- Вспомогательные генераторы (локальный System.Random) ----

    private static float NextDelay(float min, float max) => min + (float)Rng.NextDouble() * (max - min);
    private static float NextPitch(float min, float max) => min + (float)Rng.NextDouble() * (max - min);

    // ---- Публичные события для других систем (B-71) ----

    /// <summary>Монеты добычи: сундук, клад, руины — один звук на событие.</summary>
    public static void PlayLootCoin(Vector3 pos)
    {
        Ensure();
        GameAudio.PlayAt(pos, GameAudio.Coin, 0.45f, 1f);
    }

    /// <summary>Стрела попала в цель — глухой удар.</summary>
    public static void PlayArrowHit(Vector3 pos)
    {
        Ensure();
        GameAudio.PlayAt(pos, GameAudio.Thud, 0.22f, 1.6f);
    }

    // ---- Тестовый триггер (-worldsfxtest) ----

    /// <summary>B-71: принудительно проиграть звук для теста (fire/anvil/coin/arrow).</summary>
    public static void DebugTrigger(string which)
    {
        Ensure();
        var player = GameObject.Find("Player");
        Vector3 pos = player != null ? player.transform.position : Vector3.zero;
        switch (which)
        {
            case "fire":  GameAudio.PlayAt(pos, GameAudio.Fire, 0.32f, 1f); break;
            case "anvil": GameAudio.PlayAt(pos, GameAudio.Hit, 0.12f, 1.5f); break;
            case "coin":  GameAudio.PlayAt(pos, GameAudio.Coin, 0.45f, 1f); break;
            case "arrow": GameAudio.PlayAt(pos, GameAudio.Thud, 0.22f, 1.6f); break;
        }
    }
}
