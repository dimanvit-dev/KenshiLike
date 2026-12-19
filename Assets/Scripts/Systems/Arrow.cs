using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B-8: Процедурная стрела — тонкий цилиндр + оперение.
/// Лети 14 м/с, живёт 3 с, при попадании в игрока (радиус ~0.8 м) — SwordCombat.TakeDamage.
/// B-82: при попадании в землю стрела втыкается (останавливается, торцом в грунт) и остаётся
/// видимой 8 с; при попадании в игрока — прикрепляется к игроку на 4 с, затем исчезает.
/// В воздухе не более 12 стрел одновременно; воткнутых — не более 12 (старые исчезают первыми).
/// </summary>
public class Arrow : MonoBehaviour
{
    private static readonly List<Arrow> _active = new List<Arrow>();
    private static readonly List<Arrow> _stuckList = new List<Arrow>(); // B-82: воткнутые стрелы (порядок = порядок втыкания)
    private const int MaxArrows = 12;
    private const int MaxStuck = 12; // B-82: лимит воткнутых стрел (старые исчезают первыми)

    private float _life = 3f;
    private float _speed = 14f;
    private float _stuckTime = -1f; // B-82: >= 0 — стрела воткнута (отсчёт до исчезновения)
    private SwordCombat _playerCombat;
    private Transform _player;
    private GameObject _source; // источник урона (для парирования)

    /// <summary>
    /// Запустить стрелу из позиции pos в направлении dir.
    /// </summary>
    public static void Fire(Vector3 pos, Vector3 dir, GameObject source)
    {
        // Ограничение: не более MaxArrows стрел В ВОЗДУХЕ одновременно (B-82: воткнутые не считаются)
        _active.RemoveAll(a => a == null || a._life <= 0f);
        int inFlight = 0;
        foreach (var a in _active) if (a != null && a._stuckTime < 0f) inFlight++;
        if (inFlight >= MaxArrows) return;

        var go = new GameObject("Arrow");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.LookRotation(dir);
        go.transform.localScale = Vector3.one;

        // Меши: тонкий цилиндр (тело) и оперение (2 треугольника)
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = CreateArrowMesh();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = GetMaterial();

        var arrow = go.AddComponent<Arrow>();
        arrow._source = source;
        arrow._playerCombat = null;
        arrow._player = null;

        _active.Add(arrow);
    }

    private static Mesh _cachedMesh;
    private static Material _cachedMaterial;

    private static Mesh CreateArrowMesh()
    {
        if (_cachedMesh != null) return _cachedMesh;

        // Тело стрелы: цилиндр радиусом 0.02 и длиной 0.8
        var body = ProceduralMesh.TaperedCylinder(6, 0.02f, 0.015f, 0.8f, 1);

        // Оперение: два плоских треугольника на хвосте
        var fin1 = ProceduralMesh.Prim(PrimitiveType.Quad);
        var fin2 = ProceduralMesh.Prim(PrimitiveType.Quad);

        // Combine into one mesh
        var batch = new ProceduralMesh.Batch();
        batch.Add(body, ProceduralMesh.TRS(Vector3.zero, Quaternion.identity, Vector3.one), Color.white);
        batch.Add(fin1, ProceduralMesh.TRS(new Vector3(0f, 0f, 0.4f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.1f, 0.15f, 0f)), new Color(0.5f, 0.5f, 0.5f));
        batch.Add(fin2, ProceduralMesh.TRS(new Vector3(0f, 0f, 0.4f), Quaternion.Euler(-90f, 0f, 0f), new Vector3(0.1f, 0.15f, 0f)), new Color(0.5f, 0.5f, 0.5f));

        _cachedMesh = batch.Build("ArrowMesh");
        return _cachedMesh;
    }

    private static Material GetMaterial()
    {
        if (_cachedMaterial != null) return _cachedMaterial;
        _cachedMaterial = GameShaders.CreateMaterial(new Color(0.4f, 0.35f, 0.3f));
        return _cachedMaterial;
    }

    private void Update()
    {
        // B-82: воткнутая стрела — не летит, не наносит урона, исчезает по отсчёту
        if (_stuckTime >= 0f)
        {
            _stuckTime -= Time.deltaTime;
            if (_stuckTime <= 0f) Destroy(gameObject);
            return;
        }

        _life -= Time.deltaTime;
        if (_life <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        // Движение
        transform.position += transform.forward * _speed * Time.deltaTime;

        // Проверка попадания в игрока (радиус ~0.8 м)
        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
        }

        if (_player != null)
        {
            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist < 0.8f)
            {
                // Попадание в игрока
                if (_playerCombat == null)
                    _playerCombat = _player.GetComponent<SwordCombat>();
                if (_playerCombat != null)
                {
                    float damage = 6f + 1.2f * GetArcherLevel(_source);
                    _playerCombat.TakeDamage(damage, _source);
                }
                WorldSoundsManager.PlayArrowHit(transform.position); // B-71: глухой удар стрелы
                AttachToPlayer(); // B-82: стрела прикрепляется к игроку на 4 с, затем исчезает
                return;
            }
        }

        // Проверка попадания в землю (простая высота)
        var wg = FindObjectOfType<WorldGenerator>();
        if (wg != null)
        {
            float groundY = wg.GetHeight(transform.position.x, transform.position.z);
            if (transform.position.y <= groundY)
            {
                // B-82: стрела втыкается в землю (останавливается, торцом в грунт), исчезает через 8 с
                StickInGround(8f, groundY);
                return;
            }
        }
    }

    private void OnDestroy()
    {
        _active.Remove(this);
        _stuckList.Remove(this); // B-82
    }

    /// <summary>B-82: сколько стрел сейчас воткнуто (в земле или прикреплено к игроку).</summary>
    public static int StuckCount
    {
        get
        {
            _stuckList.RemoveAll(a => a == null);
            return _stuckList.Count;
        }
    }

    /// <summary>B-82: уничтожить все воткнутые стрелы (для самопроверки -arrowsticktest).</summary>
    public static void DebugClearStuck()
    {
        foreach (var a in _stuckList)
            if (a != null) Destroy(a.gameObject);
        _stuckList.Clear();
    }

    /// <summary>B-82: стрела втыкается в землю — остановка, торец утоплен чуть ниже поверхности,
    /// исчезновение через seconds; лимит MaxStuck (старые исчезают первыми).</summary>
    private void StickInGround(float seconds, float groundY)
    {
        if (_stuckTime >= 0f) return;
        _stuckTime = seconds;
        Vector3 p = transform.position;
        transform.position = new Vector3(p.x, groundY - 0.05f, p.z); // торец в грунт
        RegisterStuck();
    }

    /// <summary>B-82: стрела прикрепляется к игроку — движется вместе с ним, исчезает через 4 с.</summary>
    private void AttachToPlayer()
    {
        if (_stuckTime >= 0f) return;
        _stuckTime = 4f;
        if (_player != null) transform.SetParent(_player, true); // worldPositionStays: точка попадания сохраняется
        RegisterStuck();
    }

    /// <summary>B-82: учёт воткнутой стрелы и лимит (старые исчезают первыми).</summary>
    private void RegisterStuck()
    {
        _stuckList.Add(this);
        while (_stuckList.Count > MaxStuck)
        {
            var oldest = _stuckList[0];
            _stuckList.RemoveAt(0);
            if (oldest != null) Destroy(oldest.gameObject);
        }
    }

    private static int GetArcherLevel(GameObject source)
    {
        if (source == null) return 1;
        var bandit = source.GetComponent<Bandit>();
        if (bandit != null) return bandit.Level;
        return 1;
    }
}