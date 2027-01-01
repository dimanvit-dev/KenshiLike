using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-378 (HB22): СЌРєСЃРїРµРґРёС†РёРё-РїРѕСЂС‚Р°Р»С‹ вЂ” СЃР»СѓС‡Р°Р№РЅС‹Рµ РїРѕСЂС‚Р°Р»С‹-СЌРєСЃРїРµРґРёС†РёРё РІ СЂСѓРёРЅР°С… СЃ РѕРіСЂР°РЅРёС‡РµРЅРёРµРј
/// РїРѕ С‚РёСЂСѓ/РІСЂРµРјРµРЅРё, РІС…РѕРґ/РІС‹С…РѕРґ Рё Р»РѕРі.
/// API: SpawnPortal(pos, tier), EnterPortal(id), ExitPortal(), ActivePortals(), PortalCount().
/// РРЅС‚РµРіСЂРёСЂСѓРµС‚СЃСЏ СЃ DungeonEntrance (T-375) Рё DungeonRun (T-371).
/// </summary>
public static class DungeonPortals
{
    public class Portal
    {
        public int id;
        public Vector3 pos;
        public int tier;
        public float expiresAt;    // РґРµРЅСЊ РѕРєРѕРЅС‡Р°РЅРёСЏ (Time.time + СЃСЂРѕРє)
        public float duration;     // РІСЂРµРјСЏ Р¶РёР·РЅРё РїРѕСЂС‚Р°Р»Р° (СЃРµРє)
        public GameObject visual;
    }

    private static readonly List<Portal> _portals = new List<Portal>();
    private static int _nextId = 1;
    private static int _portalsSpawned;
    private static int _portalsEntered;
    private static int _portalsExpired;
    private static Portal _activePortal;

    /// <summary>РЎРєРѕР»СЊРєРѕ РїРѕСЂС‚Р°Р»РѕРІ РїРѕСЂРѕР¶РґРµРЅРѕ (РґР»СЏ СЃР°РјРѕРїСЂРѕРІРµСЂРєРё).&lt;/summary&gt;
    public static int PortalsSpawned => _portalsSpawned;
    /// <summary>РЎРєРѕР»СЊРєРѕ РІС…РѕРґРѕРІ РІ РїРѕСЂС‚Р°Р»С‹ СЃРґРµР»Р°РЅРѕ (РґР»СЏ СЃР°РјРѕРїСЂРѕРІРµСЂРєРё).&lt;/summary&gt;
    public static int PortalsEntered => _portalsEntered;
    /// <summary>РЎРєРѕР»СЊРєРѕ РїРѕСЂС‚Р°Р»РѕРІ РёСЃС‚РµРєР»Рѕ (РґР»СЏ СЃР°РјРѕРїСЂРѕРІРµСЂРєРё).&lt;/summary&gt;
    public static int PortalsExpired => _portalsExpired;

    /// <summary>РђРєС‚РёРІРЅС‹Рµ РїРѕСЂС‚Р°Р»С‹.&lt;/summary&gt;
    public static List<Portal> ActivePortals() => new List<Portal>(_portals);
    /// <summary>РљРѕР»РёС‡РµСЃС‚РІРѕ Р°РєС‚РёРІРЅС‹С… РїРѕСЂС‚Р°Р»РѕРІ.&lt;/summary&gt;
    public static int PortalCount() => _portals.Count;

    /// <summary>РџРѕСЂРѕРґРёС‚СЊ РїРѕСЂС‚Р°Р»-СЌРєСЃРїРµРґРёС†РёСЋ РІ С‚РѕС‡РєРµ: С‚РёСЂ 1вЂ“5, РІСЂРµРјСЏ Р¶РёР·РЅРё 60вЂ“180 СЃ, РІРёР·СѓР°Р» (СЃС„РµСЂР°).</summary>
    public static Portal SpawnPortal(Vector3 pos, int tier, float duration = 120f, bool silent = false)
    {
        tier = Mathf.Clamp(tier, 1, 5);
        duration = Mathf.Clamp(duration, 30f, 300f);

        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = $"DungeonPortal_{_nextId}";
        go.transform.position = pos + Vector3.up * 1.5f;
        go.transform.localScale = Vector3.one * (1f + tier * 0.3f);

        // Р¦РІРµС‚ РїРѕ С‚РёСЂСѓ: T1 вЂ” Р·РµР»С‘РЅС‹Р№, T5 вЂ” РєСЂР°СЃРЅС‹Р№
        var renderer = go.GetComponent<Renderer>();
        if (renderer != null)
        {
            float t = (tier - 1) / 4f; // 0..1
            renderer.material.color = Color.Lerp(Color.green, Color.red, t);
        }

        var portal = new Portal
        {
            id = _nextId++,
            pos = pos,
            tier = tier,
            expiresAt = Time.time + duration,
            duration = duration,
            visual = go
        };
        _portals.Add(portal);
        _portalsSpawned++;

        if (!silent) ControlsHint.Notice($"РџРѕСЂС‚Р°Р» СЌРєСЃРїРµРґРёС†РёРё T{tier} РѕС‚РєСЂС‹С‚ РЅР° {duration:0} СЃ");
        Debug.Log($"[DungeonPortals] РїРѕСЂС‚Р°Р» #{portal.id} (T{tier}) РїРѕСЂРѕР¶РґС‘РЅ РІ {pos}, РІСЂРµРјСЏ Р¶РёР·РЅРё {duration:0} СЃ");
        return portal;
    }

    /// <summary>Р’РѕР№С‚Рё РІ РїРѕСЂС‚Р°Р»: РїСЂРѕРІРµСЂРёС‚СЊ proxРёРјРѕСЃС‚СЊ (СЂР°РґРёСѓСЃ 3 Рј), Р·Р°РїСѓСЃС‚РёС‚СЊ DungeonRun.</summary>
    public static bool EnterPortal(int portalId, bool silent = false)
    {
        var portal = _portals.Find(p => p.id == portalId);
        if (portal == null)
        {
            if (!silent) ControlsHint.Notice("РџРѕСЂС‚Р°Р» РЅРµ РЅР°Р№РґРµРЅ");
            return false;
        }

        // РџСЂРѕРІРµСЂРєР°: РёРіСЂРѕРє СЂСЏРґРѕРј?
        var player = GameObject.Find("Player");
        if (player != null)
        {
            float dist = Vector3.Distance(player.transform.position, portal.pos);
            if (dist > 3f)
            {
                if (!silent) ControlsHint.Notice($"РџРѕРґРѕР№РґРёС‚Рµ Р±Р»РёР¶Рµ Рє РїРѕСЂС‚Р°Р»Сѓ (РґРёСЃС‚Р°РЅС†РёСЏ {dist:0} Рј)");
                return false;
            }
        }

        _activePortal = portal;
        _portalsEntered++;

        // Р—Р°РїСѓСЃС‚РёС‚СЊ Р·Р°Р±РµРі С‡РµСЂРµР· DungeonEntrance (С‚РёСЂ РїРѕСЂС‚Р°Р»Р°)
        DungeonRun.StartRun(portal.tier, silent: true);
        DungeonModifiers.RollModifiers(portal.tier, silent: true);
        DungeonTimer.StartTimer(portal.tier, silent: true);

        if (!silent) ControlsHint.Notice($"Р’С…РѕРґ РІ РїРѕСЂС‚Р°Р» СЌРєСЃРїРµРґРёС†РёРё T{portal.tier} (Р·Р°Р±РµРі РЅР°С‡Р°С‚)");
        Debug.Log($"[DungeonPortals] РІС…РѕРґ РІ РїРѕСЂС‚Р°Р» #{portal.id} (T{portal.tier}): Р·Р°Р±РµРі РЅР°С‡Р°С‚");
        return true;
    }

    /// <summary>Р’С‹Р№С‚Рё РёР· Р°РєС‚РёРІРЅРѕРіРѕ РїРѕСЂС‚Р°Р»Р°: Р·Р°РІРµСЂС€РёС‚СЊ Р·Р°Р±РµРі, СѓРґР°Р»РёС‚СЊ РїРѕСЂС‚Р°Р».</summary>
    public static void ExitPortal(bool silent = false)
    {
        if (_activePortal == null)
        {
            if (!silent) ControlsHint.Notice("РќРµС‚ Р°РєС‚РёРІРЅРѕРіРѕ РїРѕСЂС‚Р°Р»Р°");
            return;
        }

        bool cleared = DungeonRun.CurrentState == DungeonRun.RunState.Cleared;
        DungeonTimer.EndTimer(cleared, _activePortal.tier, silent: true);
        DungeonModifiers.ClearModifiers();

        // РЈРґР°Р»РёС‚СЊ РїРѕСЂС‚Р°Р» РїРѕСЃР»Рµ РёСЃРїРѕР»СЊР·РѕРІР°РЅРёСЏ (РѕРґРЅРѕСЂР°Р·РѕРІС‹Р№)
        RemovePortal(_activePortal.id);
        _activePortal = null;

        if (!silent) ControlsHint.Notice("Р’С‹С…РѕРґ РёР· РїРѕСЂС‚Р°Р»Р° СЌРєСЃРїРµРґРёС†РёРё");
        Debug.Log("[DungeonPortals] РІС‹С…РѕРґ РёР· РїРѕСЂС‚Р°Р»Р°, Р·Р°Р±РµРі Р·Р°РІРµСЂС€С‘РЅ");
    }

    private static void RemovePortal(int portalId)
    {
        var portal = _portals.Find(p => p.id == portalId);
        if (portal == null) return;

        if (portal.visual != null) Object.Destroy(portal.visual);
        _portals.Remove(portal);
    }

    /// <summary>РўРёРє: СѓРґР°Р»СЏС‚СЊ РёСЃС‚РµРєС€РёРµ РїРѕСЂС‚Р°Р»С‹ (РІС‹Р·С‹РІР°РµС‚СЃСЏ РїРµСЂРёРѕРґРёС‡РµСЃРєРё).</summary>
    public static void TickPortals()
    {
        for (int i = _portals.Count - 1; i >= 0; i--)
        {
            var portal = _portals[i];
            if (Time.time >= portal.expiresAt)
            {
                if (portal.visual != null) Object.Destroy(portal.visual);
                _portals.RemoveAt(i);
                _portalsExpired++;
                Debug.Log($"[DungeonPortals] РїРѕСЂС‚Р°Р» #{portal.id} РёСЃС‚С‘Рє");
            }
        }
    }

    /// <summary>РЎР±СЂРѕСЃ РїСЂРё РЅРѕРІРѕР№ РёРіСЂРµ.&lt;/summary&gt;
    public static void ResetForNewGame()
    {
        foreach (var p in _portals)
            if (p.visual != null) Object.Destroy(p.visual);
        _portals.Clear();
        _nextId = 1;
        _portalsSpawned = 0;
        _portalsEntered = 0;
        _portalsExpired = 0;
        _activePortal = null;
        Debug.Log("[DungeonPortals] СЃР±СЂРѕС€РµРЅРѕ РїСЂРё РЅРѕРІРѕР№ РёРіСЂРµ");
    }
}
