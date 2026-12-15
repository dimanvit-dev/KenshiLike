using UnityEngine;

namespace Poi
{
    /// <summary>
    /// Менеджер достопримечательностей: регистрирует построенные POI, ведёт счётчики,
    /// стриминг по мере движения героя (C-7).
    /// </summary>
    public class PoiManager : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<PoiInfo> _all = new System.Collections.Generic.List<PoiInfo>();
        private static readonly System.Collections.Generic.HashSet<long> _builtCells = new System.Collections.Generic.HashSet<long>();
        private static readonly System.Collections.Generic.Dictionary<long, GameObject> _roots = new System.Collections.Generic.Dictionary<long, GameObject>();
        // B-22: одноразовые награды по ячейке (сундук арены/форта, пошлина моста) — не повторяются
        private static readonly System.Collections.Generic.HashSet<long> _consumed = new System.Collections.Generic.HashSet<long>();
        private static Transform _player;
        private static float _streamingTimer;
        private const float StreamingInterval = 4f; // пересчёт раз в 4 секунды
        private const float CellSize = 220f; // шаг сетки ячеек POI
        private const float MinDistance = 150f; // минимальная дистанция до героя
        private const float MaxDistance = 350f; // максимальная дистанция до героя
        private const float UnloadDistance = 600f; // B-22: выгрузка POI дальше 600 м от точки стриминга

        /// <summary>Все построенные POI (публичный API для Agent A).</summary>
        public static System.Collections.Generic.IReadOnlyList<PoiInfo> All => _all;

        /// <summary>Счётчик POI по типу (публичный API для Agent A).</summary>
        public static int Count(PoiKind kind)
        {
            int n = 0;
            foreach (var info in _all)
                if (info.Kind == kind) n++;
            return n;
        }

        /// <summary>Проверить, занята ли ячейка сетки.</summary>
        public static bool IsCellBuilt(long cellKey) => _builtCells.Contains(cellKey);

        /// <summary>Отметить ячейку как занятую.</summary>
        public static void MarkCellBuilt(long cellKey) => _builtCells.Add(cellKey);

        /// <summary>B-22: освободить ячейку (при выгрузке POI).</summary>
        public static void UnmarkCell(long cellKey) => _builtCells.Remove(cellKey);

        /// <summary>B-22: одноразовая награда ячейки уже выдана?</summary>
        public static bool IsConsumed(long cellKey) => _consumed.Contains(cellKey);

        /// <summary>B-22: пометить ячейку — награда выдана, при перестройке не повторять.</summary>
        public static void MarkConsumed(long cellKey) => _consumed.Add(cellKey);

        /// <summary>Зарегистрировать построенный POI.</summary>
        public static void Register(PoiInfo info) => _all.Add(info);

        /// <summary>Детерминированный хэш ячейки по координатам сетки.</summary>
        public static long CellKey(int cx, int cz)
        {
            unchecked
            {
                return ((long)cx << 32) | (uint)(cz & 0xFFFFFFFF);
            }
        }

        private void Start()
        {
            // Найти игрока один раз при старте
            var playerGo = GameObject.Find("Player");
            if (playerGo != null) _player = playerGo.transform;

            // Инициализировать миры для всех типов POI (C-7: стриминг вместо стартовой постройки)
            var world = WorldGenerator.Instance;
            if (world != null)
            {
                int seed = world.Seed;
                Arena.Initialize(world, seed);
                RuinFort.Initialize(world, seed);
                Shrine.Initialize(world, seed);
                TollBridge.Initialize(world, seed);
                CaravanStop.Initialize(world, seed);
            }
        }

        private void Update()
        {
            if (_player == null) return;

            _streamingTimer -= Time.deltaTime;
            if (_streamingTimer <= 0f)
            {
                _streamingTimer = StreamingInterval;
                StreamNearbyPOI(_player.position);
            }
        }

        /// <summary>
        /// B-22: точка стриминга для самопроверки (-poitest): тот же тик, но от смещённого центра.
        /// </summary>
        public static void StreamFrom(Vector3 origin) { if (_instance != null) _instance.StreamNearbyPOI(origin); }

        private static PoiManager _instance;
        private void Awake() => _instance = this;

        /// <summary>
        /// C-7: Стриминг — искать ближайшую непостроенную ячейку в 150-350 м от героя.
        /// Строить не больше одной достопримечательности за тик, чтобы не спамить Population.
        /// B-22: сначала выгрузка POI дальше 600 м от точки стриминга (гистерезис: постройка 150-350 м).
        /// </summary>
        private void StreamNearbyPOI(Vector3 origin)
        {
            if (_player == null) return;

            Vector3 playerPos = origin;
            Vector2 playerXZ = new Vector2(playerPos.x, playerPos.z);

            UnloadFarPOI(playerXZ);

            // Ячейки вокруг героя (Agent A): раньше перебирался квадрат вокруг мирового нуля,
            // поэтому POI строились только у точки старта и исчезали, стоило отойти
            int playerCellX = Mathf.RoundToInt(playerPos.x / CellSize);
            int playerCellZ = Mathf.RoundToInt(playerPos.z / CellSize);
            int radius = Mathf.CeilToInt(MaxDistance / CellSize);

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dz = -radius; dz <= radius; dz++)
                {
                    int cx = playerCellX + dx;
                    int cz = playerCellZ + dz;
                    long cellKey = CellKey(cx, cz);
                    if (IsCellBuilt(cellKey)) continue;

                    Vector3 cellCenter = new Vector3(cx * CellSize, 0f, cz * CellSize);
                    float distance = Vector2.Distance(playerXZ, new Vector2(cellCenter.x, cellCenter.z));

                    // Строить только в диапазоне 150-350 м от героя
                    if (distance < MinDistance || distance > MaxDistance) continue;

                    // Попытка построить POI в этой ячейке (тип определяется детерминированно)
                    PoiKind kind = DeterminePOIType(cx, cz);

                    // Выгрузки POI ещё нет: без лимита население росло бы бесконечно, пока герой идёт
                    if (Count(kind) >= LimitFor(kind)) continue;

                    if (TryBuildPOI(kind, cellCenter))
                        return; // одна постройка за тик
                }
            }
        }

        /// <summary>Предел POI одного типа в мире (стриминг без выгрузки).</summary>
        private static int LimitFor(PoiKind kind) => kind switch
        {
            PoiKind.Arena => 2,
            PoiKind.RuinFort => 2,
            PoiKind.Shrine => 4,
            PoiKind.TollBridge => 3,
            PoiKind.Oasis => 3,      // B-26
            PoiKind.Watchtower => 2, // B-26
            _ => 3,
        };

        /// <summary>
        /// B-22: выгрузить POI, чей центр дальше 600 м от точки стриминга: Destroy корня,
        /// ячейка освобождается, запись уходит из _all (Count считает только активные).
        /// </summary>
        private void UnloadFarPOI(Vector2 originXZ)
        {
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                PoiInfo info = _all[i];
                float d = new Vector2(info.Pos.x - originXZ.x, info.Pos.y - originXZ.y).magnitude;
                if (d <= UnloadDistance) continue;

                if (info.Root != null) Destroy(info.Root);
                _all.RemoveAt(i);
                UnmarkCell(info.CellKey);
                _roots.Remove(info.CellKey);
                Debug.Log($"[Poi] выгружен {info.Name} ({info.Pos.x:0},{info.Pos.z:0})");
            }
        }

        /// <summary>
        /// Детерминированно определить тип POI для ячейки (арена, форт, святилище и т. д.).
        /// </summary>
        private PoiKind DeterminePOIType(int cx, int cz)
        {
            // Пространственный хэш: uint-переполнение и положительный остаток дают ровное
            // распределение. Раньше long уходил в Mathf.Abs(float) и почти все ячейки
            // превращались в арены (Agent A).
            unchecked
            {
                uint hash = (uint)(cx * 73856093) ^ (uint)(cz * 19349663);
                return (PoiKind)(hash % 8); // B-41: 8 типов (добавлен Quarry)
            }
        }

        /// <summary>
        /// Попытка построить POI заданного типа в данной позиции.
        /// Возвращает true, если постройка удалась.
        /// </summary>
        private bool TryBuildPOI(PoiKind kind, Vector3 center)
        {
            // Проверка базовых условий: суша, уклон, дистанция от городов/лагерей
            var world = WorldGenerator.Instance;
            if (world == null) return false;

            // M28: в Долине новичка опасные POI не строятся — стартовая долина безопасна
            if (BiomeMap.InStarterValley(center.x, center.z, 15f)) return false;

            if (world.WaterDepthAt(center.x, center.z) >= 0.2f) return false;
            if (world.GetSlope(center.x, center.z, 2f) > 0.5f) return false;
            // M27: не строить на косогоре — иначе половина постройки висит/уходит в склон
            if (world.HeightSpread(center.x, center.z, 6f) > 1.6f) return false;

            // M27: высота земли для всех POI (раньше center.y был 0 — каменоломня/башня/оазис висели)
            center.y = world.GetHeight(center.x, center.z);

            // Дистанция от городов и лагерей
            foreach (var city in Cities.All)
            {
                float dist = Vector3.Distance(new Vector3(center.x, 0f, center.z), city.Center);
                if (dist < 140f) return false;
            }

            foreach (var camp in BanditCamp.Camps)
            {
                float dist = Vector3.Distance(new Vector3(center.x, 0f, center.z), camp.center);
                if (dist < 140f) return false;
            }

            // Отметить ячейку как занятую
            int cx = Mathf.RoundToInt(center.x / CellSize);
            int cz = Mathf.RoundToInt(center.z / CellSize);
            long cellKey = CellKey(cx, cz);
            if (IsCellBuilt(cellKey)) return false;
            MarkCellBuilt(cellKey);

            // B-22: один корень на POI — всё содержимое ячейки (меши, сундуки, NPC) под ним,
            // выгрузка одним Destroy(root)
            var root = new GameObject($"Poi_{kind}_{cx}_{cz}");

            // Построить соответствующий тип POI
            switch (kind)
            {
                case PoiKind.Arena:
                    Arena.BuildAt(center, cellKey, root.transform);
                    break;
                case PoiKind.RuinFort:
                    RuinFort.BuildAt(center, cellKey, root.transform);
                    break;
                case PoiKind.Shrine:
                    Shrine.BuildAt(center, cellKey, root.transform);
                    break;
                case PoiKind.TollBridge:
                    TollBridge.BuildAt(center, cellKey, root.transform);
                    break;
                case PoiKind.CaravanStop:
                    CaravanStop.BuildAt(center, cellKey, root.transform);
                    break;
                case PoiKind.Oasis:
                    Oasis.BuildAt(center, cellKey, root.transform);
                    break;
                case PoiKind.Watchtower:
                    Watchtower.BuildAt(center, cellKey, root.transform);
                    break;
                case PoiKind.Quarry:
                    Quarry.TryBuild(center, WorldGenerator.Instance);
                    break;
            }

            _roots[cellKey] = root;
            return true;
        }
    }

    /// <summary>Тип достопримечательности.</summary>
    public enum PoiKind { Arena, RuinFort, Shrine, TollBridge, CaravanStop, Oasis, Watchtower, Quarry }

    /// <summary>Информация о достопримечательности.</summary>
    public struct PoiInfo
    {
        public Vector3 Pos;
        public string Name;
        public PoiKind Kind;
        public long CellKey;      // B-22: ячейка сетки (одноразовые награды)
        public GameObject Root;   // B-22: корень содержимого (выгрузка одним Destroy)
    }
}