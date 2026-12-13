using UnityEngine;

/// <summary>
/// Маркер торговца: золотой «ромб», парящий над головой, слегка покачивается и вращается.
/// Unlit-материал — видно и ночью, и с большого расстояния. Вешается на всех торговцев
/// (город, караван), чтобы их было легко найти в толпе.
/// </summary>
public class TraderMarker : MonoBehaviour
{
    private Transform _mark;
    private float _t;

    private void Awake()
    {
        var go = new GameObject("TraderMarker");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 3.15f, 0f);

        var batch = new ProceduralMesh.Batch();
        var lower = ProceduralMesh.TaperedCylinder(4, 0.03f, 0.22f, 0.28f, 1);
        var upper = ProceduralMesh.TaperedCylinder(4, 0.03f, 0.22f, 0.28f, 1);
        var gold = new Color(1f, 0.82f, 0.28f);

        batch.Add(lower, ProceduralMesh.TRS(Vector3.zero, Quaternion.identity, Vector3.one), gold);
        batch.Add(upper, ProceduralMesh.TRS(new Vector3(0f, 0.28f, 0f), Quaternion.Euler(180f, 0f, 0f), Vector3.one), gold * 1.15f);

        go.AddComponent<MeshFilter>().sharedMesh = batch.Build("TraderMarkerMesh");
        go.AddComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateUnlitMaterial(Color.white);
        _mark = go.transform;
    }

    private void Update()
    {
        if (_mark == null) return;
        _t += Time.deltaTime;
        _mark.localPosition = new Vector3(0f, 3.15f + Mathf.Sin(_t * 1.8f) * 0.1f, 0f);
        _mark.Rotate(0f, 70f * Time.deltaTime, 0f, Space.Self);
    }
}
