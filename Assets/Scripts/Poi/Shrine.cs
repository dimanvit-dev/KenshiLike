using UnityEngine;

namespace Poi
{
    /// <summary>
    /// C-3: Святилище у дороги — платформа, колонны, алтарь, жаровни, ткани; F за золото лечит.
    /// </summary>
    public class Shrine : MonoBehaviour
    {
        private static bool _initialized;
        private static WorldGenerator _world;
        private static int _seed;

        /// <summary>
        /// Инициализировать святилище: проверить ячейки и построить, если можно.
        /// </summary>
        public static void Initialize(WorldGenerator world, int seed)
        {
            if (_initialized) return;
            _initialized = true;
            _world = world;
            _seed = seed;

            // Святилище строится по сетке 300 м
            for (int cx = -2; cx <= 2; cx++)
            {
                for (int cz = -2; cz <= 2; cz++)
                {
                    long cellKey = PoiManager.CellKey(cx, cz);
                    if (PoiManager.IsCellBuilt(cellKey)) continue;

                    Vector3 center = new Vector3(cx * 300f, 0f, cz * 300f);
                    TryBuildShrine(center);
                }
            }
        }

        private static void TryBuildShrine(Vector3 center)
        {
            if (_world == null) return;

            // Ограничение Agent A: одно святилище рядом — иначе старт карты переполняется NPC.
            if (PoiManager.Count(PoiKind.Shrine) >= 1) return;

            // Проверка условий: суша, уклон, дистанция от лагерей
            if (_world.WaterDepthAt(center.x, center.z) >= 0.2f) return;
            if (_world.GetSlope(center.x, center.z, 2f) > 0.5f) return;

            foreach (var camp in BanditCamp.Camps)
            {
                float dist = Vector3.Distance(new Vector3(center.x, 0f, center.z), camp.center);
                if (dist < 80f) return;
            }

            // Отметить ячейку как занятую
            int cx = Mathf.RoundToInt(center.x / 300f);
            int cz = Mathf.RoundToInt(center.z / 300f);
            long cellKey = PoiManager.CellKey(cx, cz);
            if (PoiManager.IsCellBuilt(cellKey)) return;
            PoiManager.MarkCellBuilt(cellKey);

            // Построить геометрию святилища
            BuildShrineGeometry(center);

            // Зарегистрировать POI
            PoiInfo info = new PoiInfo
            {
                Pos = center,
                Name = "Святилище",
                Kind = PoiKind.Shrine
            };
            PoiManager.Register(info);

            Debug.Log($"[Poi] святилище построено ({center.x:0},{center.z:0})");
        }

        private static void BuildShrineGeometry(Vector3 center)
        {
            float groundY = _world.GetHeight(center.x, center.z);
            center = new Vector3(center.x, groundY, center.z);

            var batch = new ProceduralMesh.Batch();
            var stoneMat = GameShaders.CreateMaterial(new Color(0.65f, 0.62f, 0.58f));
            var woodMat = GameShaders.CreateMaterial(new Color(0.42f, 0.30f, 0.18f));
            var clothMat = GameShaders.CreateMaterial(new Color(0.75f, 0.72f, 0.68f));

            // Платформа 5×5
            const float platformSize = 5f;
            const float platformHeight = 0.3f;
            var platformMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            Matrix4x4 platformTrs = ProceduralMesh.TRS(center + Vector3.up * (platformHeight * 0.5f), Quaternion.identity, new Vector3(platformSize, platformHeight, platformSize));
            batch.Add(platformMesh, platformTrs, stoneMat.color, SurfaceCodes.Stone);

            // Две колонны
            const float columnHeight = 3f;
            const float columnRadius = 0.25f;
            var columnMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            Vector3[] columnPositions = new Vector3[]
            {
                center + new Vector3(-1.5f, platformHeight + columnHeight * 0.5f, -1.5f),
                center + new Vector3(1.5f, platformHeight + columnHeight * 0.5f, 1.5f)
            };
            foreach (var colPos in columnPositions)
            {
                Matrix4x4 colTrs = ProceduralMesh.TRS(colPos, Quaternion.identity, new Vector3(columnRadius, columnHeight, columnRadius));
                batch.Add(columnMesh, colTrs, stoneMat.color, SurfaceCodes.Stone);
            }

            // Алтарь (небольшой куб на платформе)
            const float altarSize = 1.2f;
            const float altarHeight = 0.8f;
            var altarMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            Matrix4x4 altarTrs = ProceduralMesh.TRS(center + Vector3.up * (platformHeight + altarHeight * 0.5f), Quaternion.identity, new Vector3(altarSize, altarHeight, altarSize));
            batch.Add(altarMesh, altarTrs, woodMat.color, SurfaceCodes.Wood);

            // Жаровни (два цилиндра по бокам)
            const float brazierHeight = 1f;
            const float brazierRadius = 0.3f;
            var brazierMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            Vector3[] brazierPositions = new Vector3[]
            {
                center + new Vector3(-2f, platformHeight + brazierHeight * 0.5f, 0f),
                center + new Vector3(2f, platformHeight + brazierHeight * 0.5f, 0f)
            };
            foreach (var brazPos in brazierPositions)
            {
                Matrix4x4 brazTrs = ProceduralMesh.TRS(brazPos, Quaternion.identity, new Vector3(brazierRadius, brazierHeight, brazierRadius));
                batch.Add(brazierMesh, brazTrs, woodMat.color, SurfaceCodes.Wood);
            }

            // Выцветшие ткани (плоские квадраты на колоннах)
            const float clothWidth = 0.8f;
            const float clothHeight = 2f;
            var clothMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            foreach (var colPos in columnPositions)
            {
                Vector3 clothPos = colPos + Vector3.up * 0.5f;
                Matrix4x4 clothTrs = ProceduralMesh.TRS(clothPos, Quaternion.identity, new Vector3(clothWidth, clothHeight, 0.05f));
                batch.Add(clothMesh, clothTrs, clothMat.color, SurfaceCodes.Flat);
            }

            // Камни вокруг святилища (5-7 штук)
            var rockMat = GameShaders.CreateMaterial(new Color(0.50f, 0.48f, 0.45f));
            var rockMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            for (int i = 0; i < 6; i++)
            {
                float angle = i / 6f * Mathf.PI * 2f;
                float radius = 4f + Random.Range(-0.5f, 0.5f);
                float rx = center.x + Mathf.Cos(angle) * radius;
                float rz = center.z + Mathf.Sin(angle) * radius;
                Vector3 rockPos = new Vector3(rx, _world.GetHeight(rx, rz) + 0.2f, rz);
                Quaternion rockRot = Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0f, 360f), Random.Range(-10f, 10f));
                Matrix4x4 rockTrs = ProceduralMesh.TRS(rockPos, rockRot, new Vector3(0.4f, 0.4f, 0.4f));
                batch.Add(rockMesh, rockTrs, rockMat.color, SurfaceCodes.Stone);
            }

            // Собрать меш
            Mesh shrineMesh = batch.Build("Shrine");
            var shrineGo = new GameObject("Shrine");
            // Меш уже собран в мировых координатах (Batch.Add) — объект остаётся в нуле.
            // shrineGo.transform.position = center;
            shrineGo.AddComponent<MeshFilter>().mesh = shrineMesh;
            shrineGo.AddComponent<MeshRenderer>().sharedMaterial = stoneMat;

            // Компонент взаимодействия
            shrineGo.AddComponent<ShrineAltar>();

            Debug.Log($"[Poi] святилище: платформа={platformSize:0}×{platformSize:0} м, колонн=2, алтарь={altarSize:0.0} м");
        }
    }

    /// <summary>
    /// Алтарь святилища: F за 20 золота лечит, снимает раны, +20 сытости; кулдаун 120 с.
    /// </summary>
    public class ShrineAltar : MonoBehaviour
    {
        private float _cooldown;
        private Transform _player;

        private void Update()
        {
            _cooldown -= Time.deltaTime;

            if (_player == null)
            {
                var p = GameObject.Find("Player");
                if (p != null) _player = p.transform;
                else return;
            }

            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist < 2.5f && Input.GetKeyDown(KeyCode.F))
            {
                TryOffer();
            }
        }

        private void TryOffer()
        {
            if (_cooldown > 0f)
            {
                ControlsHint.Notice("Святилище ещё не готово");
                return;
            }

            int gold = Inventory.Get("золото");
            if (gold < 20)
            {
                ControlsHint.Notice("Нужно 20 золота для подношения");
                return;
            }

            // Списать золото
            Inventory.Remove("золото", 20);

            // Полное лечение
            var player = _player.gameObject;
            var combat = player.GetComponent<SwordCombat>();
            if (combat != null)
            {
                combat.Heal(9999f); // полное лечение
            }

            // Снятие ран
            Wounds.CureAll();

            // +20 сытости
            Hunger.Restore(Hunger.Value + 20f);

            ControlsHint.Notice("Святилище приняло дар");
            GameAudio.PlayAt(transform.position, GameAudio.Hit, 0.7f, 0.9f);

            _cooldown = 120f; // кулдаун 120 секунд
        }
    }
}