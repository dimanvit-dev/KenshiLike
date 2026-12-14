using UnityEngine;

/// <summary>
/// Тренировочный манекен (Agent A): стоит в городах у площади. Удары по нему не ранят,
/// но дают немного опыта меча и силы — безопасная прокачка, как тренировка в Kenshi.
/// Меш процедурный (столб + мешок с «руками»), от удара качается и возвращается.
/// </summary>
public class TrainingDummy : MonoBehaviour
{
    private Transform _pivot;
    private float _wobble;

    /// <summary>Сколько ударов манекен уже принял (для диагностики и статистики).</summary>
    public static int TotalHits { get; private set; }

    /// <summary>Собрать манекен в точке (на земле).</summary>
    public static TrainingDummy Build(Vector3 position)
    {
        var go = new GameObject("TrainingDummy");
        go.transform.position = position;

        var dummy = go.AddComponent<TrainingDummy>();

        var pivot = new GameObject("Pivot");
        pivot.transform.SetParent(go.transform, false);
        dummy._pivot = pivot.transform;

        var wood = GameShaders.CreateMaterial(new Color(0.52f, 0.38f, 0.22f));
        var burlap = GameShaders.CreateMaterial(new Color(0.72f, 0.62f, 0.42f));

        // Столб-основание
        var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(post.GetComponent<Collider>());
        GameShaders.EnsureWhiteVertexColors(post.GetComponent<MeshFilter>().sharedMesh);
        post.name = "Post";
        post.transform.SetParent(pivot.transform, false);
        post.transform.localPosition = new Vector3(0f, 0.7f, 0f);
        post.transform.localScale = new Vector3(0.16f, 0.7f, 0.16f);
        post.GetComponent<MeshRenderer>().sharedMaterial = wood;

        // Мешок-туловище
        var torso = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(torso.GetComponent<Collider>());
        GameShaders.EnsureWhiteVertexColors(torso.GetComponent<MeshFilter>().sharedMesh);
        torso.name = "Torso";
        torso.transform.SetParent(pivot.transform, false);
        torso.transform.localPosition = new Vector3(0f, 1.45f, 0f);
        torso.transform.localScale = new Vector3(0.5f, 0.75f, 0.32f);
        torso.GetComponent<MeshRenderer>().sharedMaterial = burlap;

        // «Руки»-перекладина
        var arms = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(arms.GetComponent<Collider>());
        GameShaders.EnsureWhiteVertexColors(arms.GetComponent<MeshFilter>().sharedMesh);
        arms.name = "Arms";
        arms.transform.SetParent(pivot.transform, false);
        arms.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        arms.transform.localScale = new Vector3(1.3f, 0.16f, 0.16f);
        arms.GetComponent<MeshRenderer>().sharedMaterial = wood;

        // Голова-мешок
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(head.GetComponent<Collider>());
        GameShaders.EnsureWhiteVertexColors(head.GetComponent<MeshFilter>().sharedMesh);
        head.name = "Head";
        head.transform.SetParent(pivot.transform, false);
        head.transform.localPosition = new Vector3(0f, 1.95f, 0f);
        head.transform.localScale = new Vector3(0.34f, 0.34f, 0.34f);
        head.GetComponent<MeshRenderer>().sharedMaterial = burlap;

        dummy._restYaw = pivot.transform.eulerAngles.y;
        return dummy;
    }

    /// <summary>Удар по манекену: звук, покачивание, немного опыта.</summary>
    public void Hit(float damage, Vector3 fromPos)
    {
        TotalHits++;
        _wobble = Mathf.Min(1f, _wobble + 0.55f);

        Vector3 dir = transform.position - fromPos;
        dir.y = 0f;
        float yaw = dir.sqrMagnitude > 0.0001f ? Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg : transform.eulerAngles.y;

        GameAudio.PlayAt(transform.position + Vector3.up * 1.4f, GameAudio.Thud, 0.4f, 1.3f);
        DamagePopup.Show(transform.position + Vector3.up * 2.1f, damage, false);
        if (Time.frameCount % 6 == 0)
            BloodFX.Burst(transform.position + Vector3.up * 1.45f, new Color(0.86f, 0.78f, 0.55f), 3, 0.8f);

        Stats.AddXp(Stats.Kind.SwordSkill, 0.6f);
        Stats.AddXp(Stats.Kind.Strength, 0.25f);
        _restYaw = yaw;
    }

    private float _restYaw;

    private void Update()
    {
        if (_pivot == null) return;

        if (_wobble > 0.001f)
        {
            _wobble = Mathf.MoveTowards(_wobble, 0f, Time.deltaTime * 1.8f);
            float sway = Mathf.Sin(Time.time * 9f) * 9f * _wobble;
            _pivot.rotation = Quaternion.Euler(sway, _restYaw, sway * 0.35f);
        }
        else
        {
            _pivot.rotation = Quaternion.Euler(0f, _restYaw, 0f);
        }
    }
}
