using UnityEngine;

/// <summary>
/// T-382 (HB22): звуки редкости — процедурные звуки через GameAudio при редком луте,
/// качественном крафте и новом узле; телеметрия CountOf.
/// API: PlayRareLoot(), PlayQualityCraft(), PlayNewNode(), CountOf(eventType).
/// Интегрируется с LootChest/RuinLoot (редкий лут), CraftingUI (качественный крафт),
/// MasteryTicker (новый узел навыка).
/// </summary>
public static class RaritySfx
{
    public enum SfxEvent { RareLoot, QualityCraft, NewNode }

    private static int _rareLootCount;
    private static int _qualityCraftCount;
    private static int _newNodeCount;

    /// <summary>Сколько раз воспроизведён звук редкого лута (для самопроверки).&lt;/summary&gt;
    public static int RareLootCount => _rareLootCount;
    /// <summary>Сколько раз воспроизведён звук качественного крафта (для самопроверки).&lt;/summary&gt;
    public static int QualityCraftCount => _qualityCraftCount;
    /// <summary>Сколько раз воспроизведён звук нового узла (для самопроверки).&lt;/summary&gt;
    public static int NewNodeCount => _newNodeCount;

    /// <summary>Количество воспроизведений данного типа события (телеметрия).&lt;/summary&gt;
    public static int CountOf(SfxEvent eventType)
    {
        switch (eventType)
        {
            case SfxEvent.RareLoot: return _rareLootCount;
            case SfxEvent.QualityCraft: return _qualityCraftCount;
            case SfxEvent.NewNode: return _newNodeCount;
            default: return 0;
        }
    }

    /// <summary>Звук редкого лута: Coin + Howl (высокий pitch — «блеск»).</summary&gt;
    public static void PlayRareLoot(bool silent = false)
    {
        _rareLootCount++;
        if (!silent)
        {
            GameAudio.Play2D(GameAudio.Coin, 0.8f, 1.3f);
            GameAudio.Play2D(GameAudio.Howl, 0.5f, 1.5f);
        }
        Debug.Log($"[RaritySfx] редкий лут #{_rareLootCount}");
    }

    /// <summary>Звук качественного крафта: Parry + Block (металлический лязг).</summary&gt;
    public static void PlayQualityCraft(bool silent = false)
    {
        _qualityCraftCount++;
        if (!silent)
        {
            GameAudio.Play2D(GameAudio.Parry, 0.7f, 1.2f);
            GameAudio.Play2D(GameAudio.Block, 0.6f, 1.1f);
        }
        Debug.Log($"[RaritySfx] качественный крафт #{_qualityCraftCount}");
    }

    /// <summary>Звук нового узла навыка: UiClose + Jump (восходящий аккорд).</summary&gt;
    public static void PlayNewNode(bool silent = false)
    {
        _newNodeCount++;
        if (!silent)
        {
            GameAudio.Play2D(GameAudio.UiClose, 0.6f, 1.4f);
            GameAudio.Play2D(GameAudio.Jump, 0.5f, 1.3f);
        }
        Debug.Log($"[RaritySfx] новый узел #{_newNodeCount}");
    }

    /// <summary>Сброс при новой игре.&lt;/summary&gt;
    public static void ResetForNewGame()
    {
        _rareLootCount = 0;
        _qualityCraftCount = 0;
        _newNodeCount = 0;
        Debug.Log("[RaritySfx] сброшено при новой игре");
    }
}