using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B-8: Процедурная стрела — тонкий цилиндр + оперение.
/// Лети 14 м/с, живёт 3 с, при попадании в игрока (радиус ~0.8 м) — SwordCombat.TakeDamage,
/// при попадании в землю — исчезает. Не более 12 стрел в воздухе одновременно.
/// </summary>
public class Arrow : MonoBehaviour
{
    private static readonly List<Arrow> _active = new List<Arrow>();
    private const int MaxArrows = 12;

    private float _life = 3f;
    private float _speed = 14f;
    private SwordCombat _playerCombat;
    private Transform _player;
    private GameObject _source; // источник урона (для парирования)

    /// <summary>
    /// Запустить стрелу из позиции pos в направлении dir.
    /// </summary>
    public static void Fire(Vector3 pos, Vector3 dir, GameObject source)
    {
        // Ограничение: не более MaxArrows стрел одновременно
        _active.RemoveAll(a => a == null || a._life <= 0f);
        if (_active.Count >= MaxArrows) return;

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
                Destroy(gameObject);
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
                // Стрела вонзилась в землю — исчезает
                Destroy(gameObject);
                return;
            }
        }
    }

    private void OnDestroy()
    {
        _active.Remove(this);
    }

    private static int GetArcherLevel(GameObject source)
    {
        if (source == null) return 1;
        var bandit = source.GetComponent<Bandit>();
        if (bandit != null) return bandit.Level;
        return 1;
    }
}