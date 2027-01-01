using UnityEngine;

/// <summary>T-312 (HB02): текущая зона героя — тир, название, цвет, событие смены.</summary>
public static class ZoneInfo
{
    public static int CurrentTier { get; private set; } = 1;
    public static string CurrentName => ZoneDanger.Name(CurrentTier);
    public static string CurrentShortName => ZoneDanger.ShortName(CurrentTier);
    public static Color CurrentColor => ZoneDanger.ColorOf(CurrentTier);
    public static string LastZoneLog { get; private set; } = "";

    public static event System.Action<int, int> Changed;

    public static string NameFor(int tier) => ZoneDanger.Name(tier);
    public static Color ColorFor(int tier) => ZoneDanger.ColorOf(tier);

    public static void Tick(Vector3 pos)
    {
        int tier = ZoneDanger.TierAt(pos.x, pos.z);
        if (tier == CurrentTier) return;
        int old = CurrentTier;
        CurrentTier = tier;
        string msg = $"[Zone] {ZoneDanger.Name(old)} -> {ZoneDanger.Name(tier)}";
        LastZoneLog = msg;
        Debug.Log(msg);
        var h = Changed;
        if (h != null) h(old, tier);
    }

    public static void ForceCurrent(int tier)
    {
        CurrentTier = Mathf.Clamp(tier, ZoneDanger.MinTier, ZoneDanger.MaxTier);
    }

    public static void Reset()
    {
        CurrentTier = 1;
        LastZoneLog = "";
    }
}

/// <summary>Драйвер ZoneInfo: раз в кадр сообщает зону героя.</summary>
public class ZoneInfoDriver : MonoBehaviour
{
    private Transform _player;

    private void Update()
    {
        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p == null) return;
            _player = p.transform;
        }
        ZoneInfo.Tick(_player.position);
    }
}
