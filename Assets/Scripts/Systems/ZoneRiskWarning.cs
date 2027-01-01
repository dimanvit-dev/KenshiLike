using System;
using UnityEngine;

/// <summary>
/// T-356 (HB17): предупреждение о входе в серую/красную зону — переход даёт ControlsHint.Notice,
/// звук и событие для HUD-рамки (T-357). Драйвер следит за позицией игрока и mode-переходами.
/// API: ZoneRiskWarningState.Current (текущий режим), ModeChanged (событие), CheckMode(pos).
/// </summary>
public static class ZoneRiskWarningState
{
    /// <summary>Текущий режим зоны игрока (обновляется драйвером).</summary>
    public static ZoneRisk.RiskMode Current = ZoneRisk.RiskMode.Safe;

    /// <summary>Событие смены режима: safe → gray/red и обратно (для HUD-рамки, T-357).</summary>
    public static event Action<ZoneRisk.RiskMode> ModeChanged;

    /// <summary>Сколько предупреждений выдано (для самопроверки).</summary>
    public static int WarningsIssued { get; private set; }

    /// <summary>Проверить режим в позиции игрока; при смене — уведомление, звук и событие.</summary>
    public static void CheckMode(Vector3 playerPos)
    {
        var mode = ZoneRisk.RiskModeAt(playerPos);
        if (mode == Current) return;

        var old = Current;
        Current = mode;
        WarningsIssued++;

        switch (mode)
        {
            case ZoneRisk.RiskMode.Gray:
                ControlsHint.Notice("Серая зона: при нокауте вы потеряете часть золота (страховка снижает потери)");
                GameAudio.Play2D(GameAudio.UiClose, 0.6f, 0.8f);
                Debug.Log($"[ZoneRiskWarning] вход в СЕРУЮ зону ({ZoneRisk.ModeName(mode)})");
                break;
            case ZoneRisk.RiskMode.Red:
                ControlsHint.Notice("КРАСНАЯ ЗОНА: при нокауте теряется до половины золота! Страхуйте снаряжение в городе");
                GameAudio.Play2D(GameAudio.Thud, 0.9f, 0.7f);
                ThirdPersonCamera.Shake(0.15f);
                Debug.Log($"[ZoneRiskWarning] вход в КРАСНУЮ зону ({ZoneRisk.ModeName(mode)})");
                break;
            default:
                ControlsHint.Notice("Безопасная зона: потери при нокауте отсутствуют");
                Debug.Log($"[ZoneRiskWarning] вход в БЕЗОПАСНУЮ зону ({ZoneRisk.ModeName(mode)})");
                break;
        }

        ModeChanged?.Invoke(mode);
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        Current = ZoneRisk.RiskMode.Safe;
        WarningsIssued = 0;
        Debug.Log("[ZoneRiskWarning] сброшено при новой игре");
    }
}

/// <summary>Драйвер предупреждений о зонах: следит за позицией игрока, вызывает CheckMode при смене режима.</summary>
public class ZoneRiskWarningDriver : MonoBehaviour
{
    private Transform _player;
    private ZoneRisk.RiskMode _lastMode = ZoneRisk.RiskMode.Safe;
    private float _checkTimer;

    private void Update()
    {
        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
            return;
        }
        // Проверка каждые 0.5 с (дешевле, чем каждый кадр)
        _checkTimer -= Time.deltaTime;
        if (_checkTimer > 0f) return;
        _checkTimer = 0.5f;

        ZoneRiskWarningState.CheckMode(_player.position);
    }
}