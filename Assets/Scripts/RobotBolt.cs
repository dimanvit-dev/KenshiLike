using UnityEngine;

/// <summary>
/// Энергетический заряд робота-скаута: светящийся оранжевый «болт» летит в игрока.
/// Простой снаряд без физики: движется по прямой, гаснет о землю, по времени
/// и при попадании в героя (проверка дистанции до центра тела).
/// </summary>
public class RobotBolt : MonoBehaviour
{
    private static Material _mat;
    private static readonly Color Glow = new Color(1f, 0.58f, 0.16f);

    private Vector3 _velocity;
    private float _damage;
    private float _life = 3.5f;
    private WorldGenerator _world;
    private Transform _player;
    private SwordCombat _playerCombat;

    /// <summary>Выстрел: origin — точка вылета, dir — направление, world — для проверки земли.</summary>
    public static void Spawn(Vector3 origin, Vector3 dir, float damage, WorldGenerator world)
    {
        GameAudio.PlayAt(origin, GameAudio.RobotZap, 0.35f, Random.Range(1.3f, 1.5f)); // B-70: звук выстрела энергозаряда
        
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "RobotBolt";
        Object.Destroy(go.GetComponent<Collider>());
        GameShaders.EnsureWhiteVertexColors(go.GetComponent<MeshFilter>().sharedMesh);

        if (_mat == null) _mat = GameShaders.CreateUnlitMaterial(Glow);
        go.GetComponent<MeshRenderer>().sharedMaterial = _mat;

        go.transform.position = origin;
        go.transform.localScale = new Vector3(0.11f, 0.11f, 0.5f);
        if (dir.sqrMagnitude > 0.0001f) go.transform.rotation = Quaternion.LookRotation(dir);

        var bolt = go.AddComponent<RobotBolt>();
        bolt._velocity = dir.normalized * 17f;
        bolt._damage = damage;
        bolt._world = world;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        _life -= dt;
        if (_life <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += _velocity * dt;

        // Гаснет о землю, чтобы заряд не летел сквозь рельеф
        if (_world != null)
        {
            float ground = _world.GetHeight(transform.position.x, transform.position.z);
            if (transform.position.y < ground + 0.15f)
            {
                BloodFX.Burst(transform.position, Glow, 6, 1.4f);
                Destroy(gameObject);
                return;
            }
        }

        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
        }
        if (_player == null) return;

        Vector3 chest = _player.position + Vector3.up * 1.0f;
        if ((transform.position - chest).sqrMagnitude > 1.0f) return; // радиус попадания ~1 м

        if (_playerCombat == null) _playerCombat = _player.GetComponent<SwordCombat>();
        if (_playerCombat != null && _playerCombat.Health > 0f)
        {
            _playerCombat.TakeDamage(_damage);
            DamagePopup.Show(chest, _damage, false);
        }

        BloodFX.Burst(transform.position, Glow, 8, 1.8f);
        GameAudio.PlayAt(transform.position, GameAudio.Hit, 0.45f, 1.6f);
        Destroy(gameObject);
    }
}
