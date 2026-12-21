using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-030: Книги и летописи в руинах (Dwarf Fortress). Читаемые книги и записки появляются
/// в руинах (POI); чтение открывает участок карты (метку), рецепт или сведения о фракции.
/// Примеры: «Старая карта руин — метка на большой карте», «Записка торговца — рецепт крафта»,
/// «Хроника фракции — отношение фракции к герою».
/// </summary>
public static class RuinsBooks
{
    public enum BookType { Map, Recipe, Faction }

    public class Book
    {
        public string Id;
        public string Title;
        public string Content;
        public BookType Type;
        public Vector3? Location; // где лежит (если уже заспавнена)

        public Book(string id, string title, string content, BookType type)
        {
            Id = id; Title = title; Content = content; Type = type;
        }
    }

    private static readonly List<Book> _books = new List<Book>();
    private static float _nextSpawnTime;

    // Шаблоны книг
    private static readonly (string id, string title, string content, BookType type)[] Templates =
    {
        ("map_ruins", "Старая карта руин", "Карта показывает расположение древних руин к {direction}.", BookType.Map),
        ("recipe_leather", "Записка кожевника", "Рецепт: 3 шкуры волка + 2 ткани + 1 верёвка = кожаная броня.", BookType.Recipe),
        ("faction_dustmen", "Хроника Пыльных", "Пыльные торгуют железом и верёвкой; их репутация с вами: {reputation}.", BookType.Faction),
        ("faction_shek", "Свиток Щитов", "Щитоносцы держат оборону лагерей; их отношение: {reputation}.", BookType.Faction),
        ("map_camp", "Заметка разведчика", "Лагерь фракции {faction} находится к {direction} на расстоянии {distance} м.", BookType.Map),
    };

    /// <summary>Сгенерировать книги при новой игре (5–10 книг в случайных руинах).</summary>
    public static void GenerateForNewGame()
    {
        _books.Clear();

        int count = Random.Range(5, 11);
        for (int i = 0; i < count; i++)
        {
            var tmpl = Templates[Random.Range(0, Templates.Length)];
            var book = new Book(tmpl.id, tmpl.title, tmpl.content, tmpl.type);

            // Случайная позиция в радиусе 100–400 м от старта
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(100f, 400f);
            book.Location = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);

            _books.Add(book);
        }

        Debug.Log($"[RuinsBooks] сгенерировано книг: {_books.Count}");
    }

    /// <summary>Прочитать книгу (вызывается из UI или при подборе).</summary>
    public static void Read(string id)
    {
        var book = _books.Find(b => b.Id == id);
        if (book == null) return;

        string content = book.Content;

        // Подстановки для шаблонов
        switch (book.Type)
        {
            case BookType.Map:
                string dir = RandomDirection();
                content = content.Replace("{direction}", dir);
                break;
            case BookType.Faction:
                int rep = Reputation.Get(Faction.Dustmen); // упрощённо: всегда Dustmen
                content = content.Replace("{reputation}", rep.ToString());
                content = content.Replace("{faction}", "Пыльных");
                break;
        }

        ControlsHint.Notice($"📖 {book.Title}: {content}");
        WorldEventFeed.Report($"Прочитана книга: {book.Title}", 0, book.Location);
        Debug.Log($"[RuinsBooks] прочитана книга: {book.Title}");

        // Эффект: метка на карте (Map), уведомление о рецепте (Recipe), репутация (Faction — уже в тексте)
        if (book.Type == BookType.Map && book.Location.HasValue)
            Waypoint.Set(book.Location.Value);
    }

    private static string RandomDirection()
    {
        string[] dirs = { "северу", "юго-востоку", "западу", "северо-западу", "югу" };
        return dirs[Random.Range(0, dirs.Length)];
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame() => _books.Clear();
}

/// <summary>Драйвер книг — вызывает RuinsBooks.GenerateForNewGame при старте.</summary>
public class RuinsBooksDriver : MonoBehaviour
{
    private void Start() => RuinsBooks.GenerateForNewGame();
}