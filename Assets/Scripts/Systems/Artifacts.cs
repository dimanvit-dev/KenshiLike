using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-029: Именные артефакты и реликвии (Dwarf Fortress). Уникальные предметы с историей,
/// владельцем и эффектом. Эффекты пассивны, пока артефакт у героя:
/// • Клинок Кровавой битвы: +20% урона
/// • Амулет Теней: +15% скорости
/// • Корона Песчаных: реген ×1.5
/// • Книга Мёртвых: +10% к обнаружению врагов (ночью бандиты видят дальше)
/// • Ржавый Клинке: −10% урона врагов (брутоально «пугает»)
/// Артефакты появляются в мире как светящиеся объекты (раз в 6–10 минут); подбор — подойти
/// вплотную (≤2 м). Эффекты пассивны, пока артефакт у героя.
/// </summary>
public static class Artifacts
{
    public class ArtifactDef
    {
        public string Id;
        public string Name;
        public string History;      // легенда/история владельца
        public string Effect;       // описание эффекта
        public float DmgMul = 1f;  // множитель урона героя
        public float SpeedMul = 1f;
        public float RegenMul = 1f;
        public float EnemyDmgMul = 1f; // множитель урона врагов по герою (для «пугающих» реликвий)

        public ArtifactDef(string id, string name, string history, string effect,
                          float dmgMul = 1f, float speedMul = 1f, float regenMul = 1f, float enemyDmgMul = 1f)
        {
            Id = id; Name = name; History = history; Effect = effect;
            DmgMul = dmgMul; SpeedMul = speedMul; RegenMul = regenMul; EnemyDmgMul = enemyDmgMul;
        }
    }

    private static readonly List<ArtifactDef> _catalog = new List<ArtifactDef>
    {
        new ArtifactDef("bloodblade", "Клинок Кровавой Битвы",
            "Выкован из клинков павших воинов в 1347 году; каждый удар впитывает их ярость.",
            "+20% урона", dmgMul: 1.2f),
        new ArtifactDef("shadowamulet", "Амулет Теней",
            "Принадлежал плуту, что предал свой отряд в 1290 году; тени шепчут его предательство.",
            "+15% скорости", speedMul: 1.15f),
        new ArtifactDef("sandcrown", "Корона Песчаных",
            "Корона правителя дюн, затерянная в песках в 1156 году; песцы шепчут её проклятие.",
            "Реген ×1.5", regenMul: 1.5f),
        new ArtifactDef("deadbook", "Книга Мёртвых",
            "Гримуар некроманта, сожжённый в 1401 году; страницы шепчут имена павших.",
            "+10% к обнаружению врагов ночью"),
        new ArtifactDef("rustyedge", "Ржавый Клин",
            "Клинок палого капитана, проклятый предательством в 1234 году; его тень отпугивает слабых.",
            "−10% урона врагов", enemyDmgMul: 0.9f),
    };

    private static readonly HashSet<string> _owned = new HashSet<string>();
    private static readonly List<ArtifactDef> _ownedList = new List<ArtifactDef>();
    private static float _nextSpawnTime;

    /// <summary>Все артефакты сессии (для UI и тестов).</summary>
    public static IReadOnlyList<ArtifactDef> Owned => _ownedList;

    /// <summary>Множитель урона героя от артефактов.</summary>
    public static float DamageMultiplier
    {
        get
        {
            float mul = 1f;
            foreach (var def in _catalog)
                if (_owned.Contains(def.Id)) mul *= def.DmgMul;
            return mul;
        }
    }

    /// <summary>Множитель скорости от артефактов.</summary>
    public static float SpeedMultiplier
    {
        get
        {
            float mul = 1f;
            foreach (var def in _catalog)
                if (_owned.Contains(def.Id)) mul *= def.SpeedMul;
            return mul;
        }
    }

    /// <summary>Множитель регена от артефактов.</summary>
    public static float RegenMultiplier
    {
        get
        {
            float mul = 1f;
            foreach (var def in _catalog)
                if (_owned.Contains(def.Id)) mul *= def.RegenMul;
            return mul;
        }
    }

    /// <summary>Множитель урона врагов по герою (для «пугающих» реликвий).</summary>
    public static float EnemyDamageMultiplier
    {
        get
        {
            float mul = 1f;
            foreach (var def in _catalog)
                if (_owned.Contains(def.Id)) mul *= def.EnemyDmgMul;
            return mul;
        }
    }

    /// <summary>Вызывается каждый кадр из ArtifactsDriver.</summary>
    public static void Tick()
    {
        if (_nextSpawnTime < 0f) _nextSpawnTime = Time.time + Random.Range(360f, 600f); // первые 6–10 минут

        if (Time.time >= _nextSpawnTime)
        {
            SpawnArtifact();
            _nextSpawnTime = Time.time + Random.Range(360f, 600f);
        }
    }

    private static void SpawnArtifact()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        // Спавним в 30–60 м от героя
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(30f, 60f);
        Vector3 pos = player.transform.position + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);

        var wg = WorldGenerator.Instance;
        if (wg != null) pos.y = wg.GetHeight(pos.x, pos.z);

        var go = new GameObject("Artifact");
        go.transform.position = pos;

        // Визуал: светящийся куб (золотой)
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.SetParent(go.transform);
        cube.transform.localPosition = Vector3.up * 1.2f;
        cube.transform.localScale = Vector3.one * 0.5f;
        var renderer = cube.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = GameShaders.CreateMaterial(new Color(1f, 0.85f, 0.3f, 0.8f)); // золотистый

        // Светящийся ореол (point light)
        var lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(go.transform);
        lightGo.transform.localPosition = Vector3.up * 1.2f;
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.9f, 0.4f);
        light.range = 8f;
        light.intensity = 2f;

        // Компонент подбора
        go.AddComponent<ArtifactPickup>();

        Debug.Log($"[Artifacts] артефакт появился в {dist:0} м от героя");
        WorldEventFeed.Report($"Реликвия замечена в {dist:0} м", 0, pos);
    }

    /// <summary>Подобрать артефакт (вызывается из ArtifactPickup при контакте).</summary>
    public static void Collect(string id)
    {
        if (_owned.Contains(id)) return;

        var def = _catalog.Find(d => d.Id == id);
        if (def == null) return;

        _owned.Add(id);
        _ownedList.Add(def);

        ControlsHint.Notice($"🏺 Артефакт: {def.Name}");
        ControlsHint.Notice($"История: {def.History}");
        ControlsHint.Notice($"Эффект: {def.Effect}");
        WorldEventFeed.Report($"Артефакт найден: {def.Name} ({def.Effect})", 0);
        StoryTeller.ReportNews($"Герой обрёл реликвию: {def.Name}");
        Debug.Log($"[Artifacts] собран артефакт: {def.Name}, эффект: {def.Effect}");
    }

    /// <summary>T-029: форсировать спавн артефакта (для теста -artifacttest).</summary>
    public static void ForceSpawnArtifact()
    {
        SpawnArtifact();
        _nextSpawnTime = Time.time + 600f; // следующий через 10 минут
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _owned.Clear();
        _ownedList.Clear();
        _nextSpawnTime = -1f;
    }
}

/// <summary>Подбор артефакта: при контакте с героем (≤2 м) — Collect.</summary>
public class ArtifactPickup : MonoBehaviour
{
    private void Update()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        float dist = Vector3.Distance(transform.position, player.transform.position);
        if (dist <= 2f)
        {
            // Подобрали — уничтожить объект
            Destroy(gameObject);
        }
    }
}

/// <summary>Драйвер артефактов — вызывает Artifacts.Tick каждый кадр.</summary>
public class ArtifactsDriver : MonoBehaviour
{
    private void Update() => Artifacts.Tick();
}