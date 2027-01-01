using UnityEngine;

namespace Poi
{
    /// <summary>
    /// B-41: Каменоломня — ступенчатый карьер из глыб (3–4 яруса), леса/настил, 2–3 валуна,
    /// 2 робота-стража (уровень 4–8, SetHome(center, 8f)), ящик с железом (5–8 железа + 30–60 золота,
    /// один раз), тачка-проп; лимит 2, выгрузка за 600 м и IsConsumed как у остальных.
    /// </summary>
    public class Quarry : MonoBehaviour
    {
        private static int _count;
        private const int MaxCount = 2;

        public static int Count => _count;

        // B-44: рудные жилы — 3–4 жилы по 3–5 добыч каждая
        private static readonly System.Collections.Generic.List<OreVein> _veins = new System.Collections.Generic.List<OreVein>();

        private class OreVein
        {
            public Vector3 Pos;
            public int Remaining; // сколько добыч осталось (3–5)
        }

        /// <summary>B-46: позиция ближайшей жилы к заданной точке (для самопроверки).</summary>
        public static Vector3 NearestVeinPos(Vector3 from)
        {
            OreVein nearest = null;
            float best = float.MaxValue;
            foreach (var v in _veins)
            {
                float d = Vector3.Distance(from, v.Pos);
                if (d < best) { best = d; nearest = v; }
            }
            return nearest != null ? nearest.Pos : Vector3.zero;
        }

        /// <summary>B-46: сколько добыч осталось в ближайшей жиле (для самопроверки).</summary>
        public static int NearestVeinRemaining(Vector3 from)
        {
            OreVein nearest = null;
            float best = float.MaxValue;
            foreach (var v in _veins)
            {
                float d = Vector3.Distance(from, v.Pos);
                if (d < best) { best = d; nearest = v; }
            }
            return nearest != null ? nearest.Remaining : 0;
        }

        public static bool TryBuild(Vector3 center, WorldGenerator world)
        {
            if (_count >= MaxCount) return false;

            // M27: карьер садится на землю (раньше center.y был 0)
            center.y = world.MinHeightAround(center.x, center.z, 8f);

            var go = new GameObject($"Poi_Quarry_{(int)center.x}_{(int)center.z}");
            go.transform.position = center;
            go.AddComponent<Quarry>();
            _count++;

            // Ступенчатый карьер: 3–4 яруса из глыб
            BuildQuarry(go.transform, center, world);

            // 2 робота-стража
            SpawnRobots(center);

            // Ящик с железом (одноразовая награда)
            SpawnLootChest(center);

            // Тачка-проп
            SpawnCart(go.transform);

            // B-44: рудные жилы (3–4 жилы по 3–5 добыч)
            SpawnOreVeins(center);

            Debug.Log($"[Quarry] каменоломня построена: {_count}/{MaxCount} @ ({center.x:0},{center.z:0})");
            return true;
        }

        private void Update()
        {
            // B-44: F в 2.5 м от жилы — добыть железо
            var player = GameObject.Find("Player");
            if (player == null) return;

            if (Input.GetKeyDown(KeyCode.F))
            {
                TryMineOre(player.transform.position);
            }
        }

        private static void SpawnOreVeins(Vector3 center)
        {
            int veinCount = Random.Range(3, 5);
            for (int i = 0; i < veinCount; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float dist = Random.Range(3f, 7f);
                Vector3 veinPos = center + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                _veins.Add(new OreVein { Pos = veinPos, Remaining = Random.Range(3, 6) });
            }
            Debug.Log($"[Quarry] {veinCount} рудных жил заспавнено");
        }

        private void TryMineOre(Vector3 playerPos)
        {
            // Найти ближайшую жилу в 2.5 м
            OreVein nearest = null;
            float bestDist = 2.5f;
            foreach (var vein in _veins)
            {
                float d = Vector3.Distance(playerPos, vein.Pos);
                if (d < bestDist) { bestDist = d; nearest = vein; }
            }

            if (nearest == null) return;

            if (nearest.Remaining <= 0)
            {
                ControlsHint.Notice("Жила выработана");
                return;
            }

            // Добыть 1–2 железа
            int mined = Random.Range(1, 3);
            mined = Mathf.Min(mined, nearest.Remaining);
            // T-323 (HB12): кирка ускоряет добычу и даёт шанс бонусного железа; износ от работы
            if (Tools.RollBonus(Tools.Kind.Pick))
            {
                mined += 1;
                Debug.Log($"[Tools] кирка T{Tools.Tier(Tools.Kind.Pick)}: бонусный ресурс +1 железо");
            }
            Tools.Use(Tools.Kind.Pick);
            Inventory.Add("железо", mined);
            nearest.Remaining -= mined;

            // T-319 (HB12): шанс тирной руды от тира зоны + бонусный кусок
            int tierOre = ZoneResources.OnOreMined(nearest.Pos);

            string tierNote = tierOre > 0 ? $" (+{tierOre} руды T{ZoneResources.MaterialTier(ZoneDanger.TierAt(nearest.Pos))})" : "";
            ControlsHint.Notice($"Добыто железо: +{mined}{tierNote} (в жиле осталось {nearest.Remaining})");
            Debug.Log($"[Quarry] добыто железо: +{mined}, осталось {nearest.Remaining}");
        }

        private static void BuildQuarry(Transform root, Vector3 center, WorldGenerator world)
        {
            var batch = new ProceduralMesh.Batch();

            // 3–4 яруса ступеней
            int tiers = Random.Range(3, 5);
            float tierHeight = 1.5f;
            float tierRadius = 8f;

            for (int t = 0; t < tiers; t++)
            {
                float radius = tierRadius - t * 1.5f;
                float y = center.y + t * tierHeight;

                // Кольцо из глыб
                int blocks = 8 + t * 2;
                for (int b = 0; b < blocks; b++)
                {
                    float angle = (b / (float)blocks) * Mathf.PI * 2f;
                    float bx = center.x + Mathf.Cos(angle) * radius;
                    float bz = center.z + Mathf.Sin(angle) * radius;

                    batch.Add(ProceduralMesh.TaperedCylinder(6, 0.8f, 0.6f, tierHeight, 1),
                        ProceduralMesh.TRS(new Vector3(bx, y + tierHeight * 0.5f, bz), Quaternion.identity, Vector3.one),
                        new Color(0.5f, 0.5f, 0.52f), SurfaceCodes.Stone);
                }
            }

            // Леса/настил (простые цилиндры)
            for (int i = 0; i < 4; i++)
            {
                float angle = (i / 4f) * Mathf.PI * 2f;
                float px = center.x + Mathf.Cos(angle) * 3f;
                float pz = center.z + Mathf.Sin(angle) * 3f;
                batch.Add(ProceduralMesh.TaperedCylinder(4, 0.1f, 0.1f, 3f, 1),
                    ProceduralMesh.TRS(new Vector3(px, center.y + 1.5f, pz), Quaternion.identity, Vector3.one),
                    new Color(0.4f, 0.3f, 0.2f), SurfaceCodes.Wood);
            }

            // 2–3 валуна
            int boulders = Random.Range(2, 4);
            for (int i = 0; i < boulders; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float dist = Random.Range(4f, 8f);
                float bx = center.x + Mathf.Cos(angle) * dist;
                float bz = center.z + Mathf.Sin(angle) * dist;
                batch.Add(ProceduralMesh.TaperedCylinder(5, 0.6f, 0.5f, 0.8f, 1),
                    ProceduralMesh.TRS(new Vector3(bx, center.y + 0.4f, bz), Quaternion.identity, Vector3.one),
                    new Color(0.55f, 0.55f, 0.57f), SurfaceCodes.Stone);
            }

            var mesh = batch.Build("QuarryMesh");
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateMaterial(Color.white);
        }

        private static void SpawnRobots(Vector3 center)
        {
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Robot");
                go.transform.position = center + new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-5f, 5f));
                Robot.ForceNextLevel(Random.Range(4, 9));
                go.AddComponent<Robot>();
                go.GetComponent<Robot>().SetHome(center, 8f);
            }
            Debug.Log("[Quarry] 2 робота-стража заспавнены");
        }

        private static void SpawnLootChest(Vector3 center)
        {
            // Ящик с железом и золотом (одноразовая награда, ячейка POI)
            int cx = Mathf.RoundToInt(center.x / 220f);
            int cz = Mathf.RoundToInt(center.z / 220f);
            long cellKey = PoiManager.CellKey(cx, cz);
            if (PoiManager.IsConsumed(cellKey)) return;

            var go = new GameObject("QuarryLoot");
            go.transform.position = center + Vector3.up * 0.5f;
            // Упрощённо: сразу выдать награду при подходе (F рядом)
            go.AddComponent<LootChest>();
            Debug.Log("[Quarry] ящик с лутом заспавнен");
        }

        private static void SpawnCart(Transform root)
        {
            // Тачка-проп (простая коробка на цилиндрах)
            var cartGo = new GameObject("Cart");
            cartGo.transform.parent = root;
            cartGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);

            var boxGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boxGo.transform.parent = cartGo.transform;
            boxGo.transform.localPosition = Vector3.up * 0.5f;
            boxGo.transform.localScale = new Vector3(1.5f, 0.8f, 1f);
            boxGo.GetComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateMaterial(new Color(0.5f, 0.35f, 0.2f));

            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0 ? -0.6f : 0.6f);
                var wheelGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheelGo.transform.parent = cartGo.transform;
                wheelGo.transform.localPosition = new Vector3(x, 0.3f, 0f);
                wheelGo.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheelGo.transform.localScale = new Vector3(0.4f, 0.1f, 0.4f);
                wheelGo.GetComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateMaterial(new Color(0.3f, 0.2f, 0.1f));
            }
        }
    }
}