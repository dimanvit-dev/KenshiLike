using UnityEngine;

/// <summary>
/// Небо: купол с вертикальным градиентом (горизонт -> зенит) + процедурные
/// облака (кластеры сплюснутых сфер), медленно дрейфующие вокруг оси Y.
/// Шейдер Sky без тумана; порядок очередей: купол (999), облака (1000),
/// игровой рельеф (2000) — облака не проваливаются за горизонт.
/// </summary>
public class SkyAndClouds : MonoBehaviour
{
    private Transform _clouds;
    private Transform _dome;

    /// <summary>Статические ссылки на материалы неба/облаков: DayNightCycle тонировает их ночью.</summary>
    public static Material SkyMat;
    public static Material CloudMat;

    private void Awake()
    {
        BuildDome();
        BuildClouds();
    }

    private void BuildDome()
    {
        var sphere = Object.Instantiate(ProceduralMesh.Prim(PrimitiveType.Sphere));
        var v = sphere.vertices;
        var colors = new Color[v.Length];

        // Пыльное небо Kenshi: глухой горизонт, приглушённый зенит
        Color horizon = new Color(0.74f, 0.66f, 0.52f);
        Color zenith  = new Color(0.42f, 0.50f, 0.60f);
        Color below   = new Color(0.55f, 0.50f, 0.42f);

        for (int i = 0; i < v.Length; i++)
        {
            float t = Mathf.Clamp01(v[i].y * 2f + 0.5f); // примитив: радиус 0.5
            colors[i] = t > 0.5f
                ? Color.Lerp(horizon, zenith, (t - 0.5f) * 2f)
                : Color.Lerp(below, horizon, t * 2f);
        }
        sphere.SetColors(colors);

        var go = new GameObject("SkyDome");
        // Корневой объект мира: НЕ наследует поворот игрока (иначе небо/облака
        // крутятся вместе с персонажем). Позиция синхронизируется в Update.
        go.AddComponent<MeshFilter>().sharedMesh = sphere;
        var mat = GameShaders.CreateSkyMaterial(Color.white);
        mat.renderQueue = 998;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        SkyMat = mat;
        go.transform.localScale = Vector3.one * 1120f; // радиус 560
        _dome = go.transform;
    }

    private void BuildClouds()
    {
        var batch = new ProceduralMesh.Batch();
        var sphere = ProceduralMesh.Prim(PrimitiveType.Sphere);

        const int clusters = 16;
        for (int c = 0; c < clusters; c++)
        {
            // Кольцо вокруг карты на дистанции 150-500 м: облака видны у горизонта,
            // но не висят над игровой зоной. Высота 20-80 м — в видимой полосе неба.
            float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float rad = Random.Range(150f, 500f);
            Vector3 center = new Vector3(Mathf.Cos(ang) * rad, Random.Range(20f, 80f), Mathf.Sin(ang) * rad);
            float tint = Random.Range(0.88f, 1.0f);

            int blobs = Random.Range(4, 8);
            for (int b = 0; b < blobs; b++)
            {
                Vector3 off = new Vector3(Random.Range(-18f, 18f), Random.Range(-2f, 3f), Random.Range(-10f, 10f));
                Vector3 scale = new Vector3(Random.Range(10f, 26f), Random.Range(3f, 7f), Random.Range(8f, 14f));
                batch.Add(sphere, ProceduralMesh.TRS(center + off, Quaternion.identity, scale),
                    new Color(tint, tint, tint));
            }
        }

        var mesh = batch.Build("CloudsMesh");
        Debug.Log($"[Sky] облаков: {batch.VertexCount} вершин, {batch.TriangleCount} треугольников");
        var go = new GameObject("Clouds");
        // Корневой объект мира: не наследует поворот игрока.
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mat = GameShaders.CreateSkyMaterial(Color.white);
        CloudMat = mat;
        mat.renderQueue = 999; // после купола (998)
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        // Облака НЕ отбрасывают тени от направленного света — тени от облаков
        // рисуются отдельно мягким процедурным слоем (CloudShadow на рельефе).
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        _clouds = go.transform;
    }

    private void Update()
    {
        // Небо и облака следуют за ПОЗИЦИЕЙ игрока (XZ), но не за его вращением:
        // облака всегда равномерно по горизонту и не «крутятся» при повороте персонажа.
        Vector3 p = transform.position;
        if (_dome != null)
            _dome.position = new Vector3(p.x, 0f, p.z);
        if (_clouds != null)
        {
            _clouds.position = new Vector3(p.x, 0f, p.z);
            _clouds.Rotate(0f, 0.5f * Time.deltaTime, 0f, Space.World);
        }

        // DIAG: видно ли облака вообще (редко — чтобы не засорять лог)
        if (_clouds != null && Time.frameCount % 1800 == 0)
        {
            var mr = _clouds.GetComponent<MeshRenderer>();
            var mf = _clouds.GetComponent<MeshFilter>();
            var cam = Camera.main;
            Debug.Log($"[Sky DIAG] clouds isVisible={mr.isVisible}, bounds={mr.bounds.size}, " +
                      $"center={mr.bounds.center}, distToCam={(cam != null ? Vector3.Distance(mr.bounds.center, cam.transform.position) : -1f):F1}, " +
                      $"matQueue={mr.sharedMaterial.renderQueue}, shader={mr.sharedMaterial.shader.name}, mesh tris={(mf.sharedMesh ? mf.sharedMesh.triangles.Length / 3 : -1)}");
        }
    }
}