using UnityEngine;

namespace Poi
{
    /// <summary>
    /// C-5: Караванная стоянка — навес, костёр, вьючные животные, тюки; отдых у костра ускоряет лечение.
    /// </summary>
    public class CaravanStop : MonoBehaviour
    {
        private static bool _initialized;
        private static WorldGenerator _world;
        private static int _seed;

        /// <summary>
        /// Инициализировать караванную стоянку: проверить ячейки и построить, если можно.
        /// </summary>
        public static void Initialize(WorldGenerator world, int seed)
        {
            if (_initialized) return;
            _initialized = true;
            _world = world;
            _seed = seed;

            // Стоянка строится по сетке 320 м
            for (int cx = -2; cx <= 2; cx++)
            {
                for (int cz = -2; cz <= 2; cz++)
                {
                    long cellKey = PoiManager.CellKey(cx * 11111 + 22222, cz * 33333 + 44444); // свой хэш для стоянок
                    if (PoiManager.IsCellBuilt(cellKey)) continue;

                    Vector3 center = new Vector3(cx * 320f, 0f, cz * 320f);
                    TryBuildStop(center);
                }
            }
        }

        private static void TryBuildStop(Vector3 center)
        {
            if (_world == null) return;

            // Ограничение Agent A: одна стоянка рядом — иначе старт карты переполняется NPC.
            if (PoiManager.Count(PoiKind.CaravanStop) >= 1) return;

            // Проверка условий: суша, уклон, дистанция от городов
            if (_world.WaterDepthAt(center.x, center.z) >= 0.2f) return;
            if (_world.GetSlope(center.x, center.z, 2f) > 0.5f) return;

            foreach (var city in Cities.All)
            {
                float dist = Vector3.Distance(new Vector3(center.x, 0f, center.z), city.Center);
                if (dist < 100f) return;
            }

            // Отметить ячейку как занятую
            int cx = Mathf.RoundToInt(center.x / 320f);
            int cz = Mathf.RoundToInt(center.z / 320f);
            long cellKey = PoiManager.CellKey(cx * 11111 + 22222, cz * 33333 + 44444);
            if (PoiManager.IsCellBuilt(cellKey)) return;
            PoiManager.MarkCellBuilt(cellKey);

            // Построить геометрию стоянки
            BuildStopGeometry(center);

            // Зарегистрировать POI
            PoiInfo info = new PoiInfo
            {
                Pos = center,
                Name = "Караванная стоянка",
                Kind = PoiKind.CaravanStop
            };
            PoiManager.Register(info);

            Debug.Log($"[Poi] караванная стоянка построена ({center.x:0},{center.z:0})");
        }

        private static void BuildStopGeometry(Vector3 center)
        {
            float groundY = _world.GetHeight(center.x, center.z);
            center = new Vector3(center.x, groundY, center.z);

            var batch = new ProceduralMesh.Batch();
            var woodMat = GameShaders.CreateMaterial(new Color(0.42f, 0.30f, 0.18f));
            var clothMat = GameShaders.CreateMaterial(new Color(0.68f, 0.55f, 0.38f));
            var fireMat = GameShaders.CreateMaterial(new Color(0.95f, 0.45f, 0.15f));

            // Навес на 4 столбах
            const float canopySize = 6f;
            const float canopyHeight = 2.5f;
            const float postRadius = 0.15f;
            var postMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            var canopyMesh = ProceduralMesh.Prim(PrimitiveType.Cube);

            Vector3[] postPositions = new Vector3[]
            {
                center + new Vector3(-canopySize * 0.5f, canopyHeight * 0.5f, -canopySize * 0.5f),
                center + new Vector3(canopySize * 0.5f, canopyHeight * 0.5f, -canopySize * 0.5f),
                center + new Vector3(-canopySize * 0.5f, canopyHeight * 0.5f, canopySize * 0.5f),
                center + new Vector3(canopySize * 0.5f, canopyHeight * 0.5f, canopySize * 0.5f)
            };
            foreach (var postPos in postPositions)
            {
                Matrix4x4 postTrs = ProceduralMesh.TRS(postPos, Quaternion.identity, new Vector3(postRadius, canopyHeight, postRadius));
                batch.Add(postMesh, postTrs, woodMat.color, SurfaceCodes.Wood);
            }

            // Навес (крыша)
            Matrix4x4 canopyTrs = ProceduralMesh.TRS(center + Vector3.up * canopyHeight, Quaternion.identity, new Vector3(canopySize, 0.1f, canopySize));
            batch.Add(canopyMesh, canopyTrs, clothMat.color, SurfaceCodes.Flat);

            // Костёр (чаша + оранжевые язычки)
            const float fireBowlRadius = 0.5f;
            const float fireBowlHeight = 0.3f;
            var bowlMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            Matrix4x4 bowlTrs = ProceduralMesh.TRS(center + Vector3.up * (fireBowlHeight * 0.5f), Quaternion.identity, new Vector3(fireBowlRadius, fireBowlHeight, fireBowlRadius));
            batch.Add(bowlMesh, bowlTrs, woodMat.color, SurfaceCodes.Flat);

            // Огненные язычки (несколько конусов)
            var flameMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            for (int i = 0; i < 5; i++)
            {
                float angle = i / 5f * Mathf.PI * 2f;
                float radius = 0.2f;
                Vector3 flamePos = center + new Vector3(Mathf.Cos(angle) * radius, fireBowlHeight + 0.3f, Mathf.Sin(angle) * radius);
                Matrix4x4 flameTrs = ProceduralMesh.TRS(flamePos, Quaternion.identity, new Vector3(0.15f, 0.6f, 0.15f));
                batch.Add(flameMesh, flameTrs, fireMat.color, SurfaceCodes.Flat);
            }

            // Вьючные животные (2-3 «верблюда» из призм)
            const int animalCount = 3;
            for (int i = 0; i < animalCount; i++)
            {
                float x = center.x + Random.Range(-8f, 8f);
                float z = center.z + Random.Range(-6f, 6f);
                Vector3 animalPos = new Vector3(x, _world.GetHeight(x, z), z);
                BuildCamelProp(batch, animalPos, woodMat);
            }

            // Тюки (коробки рядом с навесом)
            var crateMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            for (int i = 0; i < 4; i++)
            {
                float x = center.x + Random.Range(-2f, 2f);
                float z = center.z + canopySize * 0.5f + 1f + i * 0.8f;
                Vector3 cratePos = new Vector3(x, _world.GetHeight(x, z) + 0.3f, z);
                Matrix4x4 crateTrs = ProceduralMesh.TRS(cratePos, Quaternion.identity, new Vector3(0.6f, 0.6f, 0.6f));
                batch.Add(crateMesh, crateTrs, woodMat.color, SurfaceCodes.Wood);
            }

            // Поилка (небольшой цилиндр)
            var troughMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            Vector3 troughPos = center + new Vector3(3f, 0.15f, -2f);
            Matrix4x4 troughTrs = ProceduralMesh.TRS(troughPos, Quaternion.identity, new Vector3(0.4f, 0.3f, 0.4f));
            batch.Add(troughMesh, troughTrs, woodMat.color, SurfaceCodes.Wood);

            // Собрать меш
            Mesh stopMesh = batch.Build("CaravanStop");
            var stopGo = new GameObject("CaravanStop");
            // Меш уже собран в мировых координатах (Batch.Add) — объект остаётся в нуле.
            // stopGo.transform.position = center;
            stopGo.AddComponent<MeshFilter>().mesh = stopMesh;
            stopGo.AddComponent<MeshRenderer>().sharedMaterial = woodMat;

            // Компонент отдыха у костра
            stopGo.AddComponent<RestAtFire>();

            Debug.Log($"[Poi] караванная стоянка: навес={canopySize:0}×{canopySize:0} м, животных={animalCount}, тюков=4");
        }

        private static void BuildCamelProp(ProceduralMesh.Batch batch, Vector3 pos, Material mat)
        {
            // Процедурный «верблюд» из призм: тело, горб, ноги, голова
            var bodyMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            var humpMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            var legMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            var headMesh = ProceduralMesh.Prim(PrimitiveType.Cube);

            // Тело
            Matrix4x4 bodyTrs = ProceduralMesh.TRS(pos + Vector3.up * 1f, Quaternion.identity, new Vector3(1.5f, 0.8f, 0.6f));
            batch.Add(bodyMesh, bodyTrs, mat.color, SurfaceCodes.Flat);

            // Горб
            Matrix4x4 humpTrs = ProceduralMesh.TRS(pos + Vector3.up * 1.6f, Quaternion.identity, new Vector3(0.5f, 0.4f, 0.5f));
            batch.Add(humpMesh, humpTrs, mat.color, SurfaceCodes.Flat);

            // Ноги (4 штуки)
            for (int i = 0; i < 4; i++)
            {
                float xOffset = i < 2 ? -0.5f : 0.5f;
                float zOffset = i % 2 == 0 ? -0.2f : 0.2f;
                Vector3 legPos = pos + new Vector3(xOffset, 0.4f, zOffset);
                Matrix4x4 legTrs = ProceduralMesh.TRS(legPos, Quaternion.identity, new Vector3(0.1f, 0.8f, 0.1f));
                batch.Add(legMesh, legTrs, mat.color, SurfaceCodes.Flat);
            }

            // Голова
            Matrix4x4 headTrs = ProceduralMesh.TRS(pos + new Vector3(0.9f, 1.4f, 0f), Quaternion.identity, new Vector3(0.3f, 0.3f, 0.3f));
            batch.Add(headMesh, headTrs, mat.color, SurfaceCodes.Flat);
        }
    }

    /// <summary>Отдых у костра: стоя в 2.5 м от костра 5 секунд — HP восстанавливается в 2 раза быстрее.</summary>
    public class RestAtFire : MonoBehaviour
    {
        private float _restTimer;
        private float _notifyTimer;
        private Transform _player;
        private SwordCombat _combat;

        private void Update()
        {
            _notifyTimer -= Time.deltaTime;

            if (_player == null)
            {
                var p = GameObject.Find("Player");
                if (p != null)
                {
                    _player = p.transform;
                    _combat = p.GetComponent<SwordCombat>();
                }
                else return;
            }

            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist < 2.5f)
            {
                _restTimer += Time.deltaTime;
                if (_restTimer >= 5f)
                {
                    // Восстановить 2 HP/с (в 2 раза быстрее обычного)
                    if (_combat != null)
                    {
                        _combat.Heal(2f * Time.deltaTime);
                    }
                    _restTimer = 0f; // сброс, чтобы не спамить уведомлением

                    if (_notifyTimer <= 0f)
                    {
                        ControlsHint.Notice("Отдых у костра");
                        _notifyTimer = 10f; // уведомление не чаще раза в 10 секунд
                    }
                }
            }
            else
            {
                _restTimer = 0f;
            }
        }
    }
}