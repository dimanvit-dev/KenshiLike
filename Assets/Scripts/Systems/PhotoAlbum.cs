using UnityEngine;

/// <summary>
/// T-283: Фотоальбом и зарисовки мест (Kenshi/Bannerlord). Редкие виды, животные и
/// легендарные места заносятся в альбом; коллекционеры и путешественники платят за
/// полные коллекции. Упрощённо:
/// — PhotoAlbum.Add(): добавить зарисовку;
/// — счётчики: Sketched, Collections.
/// </summary>
public static class PhotoAlbum
{
    private static int _sketched;
    private static int _collections;

    /// <summary>Зарисовок сделано.</summary>
    public static int Sketched => _sketched;
    /// <summary>Коллекций продано.</summary>
    public static int Collections => _collections;

    /// <summary>T-283: добавить зарисовку в альбом.</summary>
    public static void Add()
    {
        _sketched++;
        ControlsHint.Notice("📸 Зарисовка добавлена в альбом");
        Debug.Log($"[PhotoAlbum] зарисовка #{_sketched}");
    }

    /// <summary>T-283: продать полную коллекцию.</summary>
    public static void SellCollection()
    {
        _collections++;
        int gold = Random.Range(20, 60);
        Inventory.Add("золото", gold, false);
        ControlsHint.Notice($"📸 Коллекция продана: +{gold} золота");
        Debug.Log($"[PhotoAlbum] продажа #{_collections}: +{gold}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _sketched = 0;
        _collections = 0;
    }
}