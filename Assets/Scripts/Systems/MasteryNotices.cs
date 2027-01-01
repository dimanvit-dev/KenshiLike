using UnityEngine;

/// <summary>T-305 (HB01): уведомления о новых рангах и узлах мастерства без спама.</summary>
public static class MasteryNotices
{
    private static float _lastNoticeTime = -10f;

    public static void RankUp(string branchId, string branchName, int oldLevel, int newLevel, string rank)
    {
        if (Time.unscaledTime - _lastNoticeTime < 0.35f) return;
        _lastNoticeTime = Time.unscaledTime;
        ControlsHint.Notice($"Мастерство: {branchName} — {rank} (ур. {newLevel})");
        Debug.Log($"[Mastery] {branchId}: уровень {oldLevel}->{newLevel} ({rank})");
        PlayChime(1.55f);
    }

    public static void NodeUnlocked(string nodeId, string title)
    {
        if (Time.unscaledTime - _lastNoticeTime < 0.35f) return;
        _lastNoticeTime = Time.unscaledTime;
        ControlsHint.Notice($"Destiny Board: открыт узел «{title}»");
        Debug.Log($"[Mastery] узел открыт: {nodeId} — {title}");
        PlayChime(1.8f);
    }

    private static void PlayChime(float pitch)
    {
        var p = GameObject.Find("Player");
        if (p == null || GameAudio.Hit == null) return;
        GameAudio.PlayAt(p.transform.position + Vector3.up, GameAudio.Hit, 0.28f, pitch);
    }
}
