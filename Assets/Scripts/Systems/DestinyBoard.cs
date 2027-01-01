using System.Collections.Generic;
using UnityEngine;

/// <summary>T-304 (HB01): дерево узлов Destiny Board — 12 веток × 5 тиров.</summary>
public static class DestinyBoard
{
    public class BranchDef
    {
        public string Id;
        public string Name;
        public string Category; // "Оружие", "Броня", "Ремёсла"
    }

    public class NodeDef
    {
        public string Id;
        public string Branch;
        public int Tier;
        public string Title;
        public string Bonus;
        public int RequiredLevel;
        public string Requires;
    }

    [System.Serializable]
    private class BoardState
    {
        public List<string> nodes = new List<string>();
    }

    public static readonly BranchDef[] Branches =
    {
        new BranchDef { Id = "sword", Name = "Меч", Category = "Оружие" },
        new BranchDef { Id = "spear", Name = "Копьё", Category = "Оружие" },
        new BranchDef { Id = "hammer", Name = "Дробящее", Category = "Оружие" },
        new BranchDef { Id = "sickle", Name = "Серп", Category = "Оружие" },
        new BranchDef { Id = "light", Name = "Лёгкая броня", Category = "Броня" },
        new BranchDef { Id = "medium", Name = "Средняя броня", Category = "Броня" },
        new BranchDef { Id = "heavy", Name = "Тяжёлая броня", Category = "Броня" },
        new BranchDef { Id = "blacksmith", Name = "Кузнец", Category = "Ремёсла" },
        new BranchDef { Id = "tailor", Name = "Портной", Category = "Ремёсла" },
        new BranchDef { Id = "carpenter", Name = "Плотник", Category = "Ремёсла" },
        new BranchDef { Id = "alchemist", Name = "Алхимик", Category = "Ремёсла" },
        new BranchDef { Id = "cook", Name = "Повар", Category = "Ремёсла" },
    };

    private static readonly List<NodeDef> _nodes = BuildNodes();
    private static readonly Dictionary<string, NodeDef> _byId = BuildIndex();
    private static readonly HashSet<string> _unlocked = new HashSet<string>();

    private static List<NodeDef> BuildNodes()
    {
        var list = new List<NodeDef>();
        foreach (var b in Branches)
        {
            for (int tier = 1; tier <= 5; tier++)
            {
                string bonus;
                if (b.Category == "Оружие") bonus = $"+2% урона ветки «{b.Name}»";
                else if (b.Category == "Броня") bonus = $"+1.5% защиты ветки «{b.Name}»";
                else bonus = "+1% шанс экономии материалов и качества";
                list.Add(new NodeDef
                {
                    Id = b.Id + "_" + tier,
                    Branch = b.Id,
                    Tier = tier,
                    Title = b.Name + " · ранг " + tier,
                    Bonus = bonus,
                    RequiredLevel = tier * 2,
                    Requires = tier > 1 ? b.Id + "_" + (tier - 1) : ""
                });
            }
        }
        return list;
    }

    private static Dictionary<string, NodeDef> BuildIndex()
    {
        var d = new Dictionary<string, NodeDef>();
        foreach (var n in _nodes) d[n.Id] = n;
        return d;
    }

    public static IReadOnlyList<NodeDef> AllNodes => _nodes;

    public static IEnumerable<NodeDef> NodesOf(string branch)
    {
        foreach (var n in _nodes) if (n.Branch == branch) yield return n;
    }

    public static NodeDef GetNode(string id)
    {
        NodeDef n;
        return !string.IsNullOrEmpty(id) && _byId.TryGetValue(id, out n) ? n : null;
    }

    public static bool IsUnlocked(string id) => !string.IsNullOrEmpty(id) && _unlocked.Contains(id);

    public static int UnlockedCount(string branch)
    {
        int c = 0;
        foreach (var n in _nodes)
            if (n.Branch == branch && _unlocked.Contains(n.Id)) c++;
        return c;
    }

    public static string BranchName(string branch)
    {
        foreach (var b in Branches) if (b.Id == branch) return b.Name;
        return branch;
    }

    public static string CategoryOf(string branch)
    {
        foreach (var b in Branches) if (b.Id == branch) return b.Category;
        return "";
    }

    /// <summary>Уровень мастерства ветки (из Weapon/Armor/CraftMastery).</summary>
    public static int MasteryLevel(string branch)
    {
        foreach (var b in Branches)
            if (b.Id == branch)
            {
                if (b.Category == "Оружие") return WeaponMastery.Level(branch);
                if (b.Category == "Броня") return ArmorMastery.Level(branch);
                return CraftMastery.Level(branch);
            }
        return 0;
    }

    public static float MasteryProgress(string branch)
    {
        foreach (var b in Branches)
            if (b.Id == branch)
            {
                if (b.Category == "Оружие") return WeaponMastery.Progress(branch);
                if (b.Category == "Броня") return ArmorMastery.Progress(branch);
                return CraftMastery.Progress(branch);
            }
        return 0f;
    }

    public static string MasteryRank(string branch)
    {
        foreach (var b in Branches)
            if (b.Id == branch)
            {
                if (b.Category == "Оружие") return WeaponMastery.RankName(WeaponMastery.Level(branch));
                if (b.Category == "Броня") return ArmorMastery.RankName(ArmorMastery.Level(branch));
                return CraftMastery.RankName(CraftMastery.Level(branch));
            }
        return "";
    }

    /// <summary>Открыть узел вручную (кнопка в экране F4).</summary>
    public static bool TryUnlock(string nodeId, out string reason)
    {
        var n = GetNode(nodeId);
        if (n == null) { reason = "неизвестный узел"; return false; }
        if (IsUnlocked(nodeId)) { reason = "уже открыт"; return false; }
        if (!string.IsNullOrEmpty(n.Requires) && !IsUnlocked(n.Requires)) { reason = "сначала откройте предыдущий узел"; return false; }
        int lvl = MasteryLevel(n.Branch);
        if (lvl < n.RequiredLevel) { reason = $"нужен уровень мастерства {n.RequiredLevel} (сейчас {lvl})"; return false; }
        _unlocked.Add(nodeId);
        MasteryNotices.NodeUnlocked(nodeId, n.Title);
        reason = "";
        return true;
    }

    public static List<string> ExportNodes()
    {
        var list = new List<string>(_unlocked);
        list.Sort();
        return list;
    }

    public static void ImportNodes(IEnumerable<string> nodes)
    {
        _unlocked.Clear();
        if (nodes == null) return;
        foreach (var id in nodes)
            if (!string.IsNullOrEmpty(id) && _byId.ContainsKey(id)) _unlocked.Add(id);
    }

    public static string ExportJson()
    {
        var st = new BoardState { nodes = ExportNodes() };
        return JsonUtility.ToJson(st);
    }

    public static void ImportJson(string json)
    {
        if (string.IsNullOrEmpty(json)) { _unlocked.Clear(); return; }
        var st = JsonUtility.FromJson<BoardState>(json);
        ImportNodes(st != null ? st.nodes : null);
    }

    public static void ResetAll() => _unlocked.Clear();
}
