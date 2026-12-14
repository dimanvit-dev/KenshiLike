using UnityEngine;

/// <summary>
/// Скрытые флаги запуска для самопроверки систем Agent B без ввода с клавиатуры:
///   -loottest — трупы и обыск по F (B-17).
/// Без флагов компонент не создаётся. Результаты — строки [LootTest] в Player.log.
/// </summary>
public class DebugHooks : MonoBehaviour
{
    private static DebugHooks _instance;
    private static bool _loot;
    private float _t;
    private int _lootStep;

    public static void Ensure()
    {
        if (_instance != null) return;
        foreach (var arg in System.Environment.GetCommandLineArgs())
            if (arg == "-loottest") _loot = true;
        if (!_loot) return;
        _instance = new GameObject("DebugHooks").AddComponent<DebugHooks>();
    }

    private void Update()
    {
        _t += Time.deltaTime;

        if (_loot)
        {
            // Шаги: 2 с — трупы у героя, 4 с — обыск и повторный обыск, 6 с — лимит трупов,
            // 70 с — первые трупы отлежали 60 с и ушли
            if (_lootStep == 0 && _t >= 2f) { _lootStep = 1; Debug.Log("[LootTest] " + CorpseLoot.SelfTest(0)); }
            else if (_lootStep == 1 && _t >= 4f) { _lootStep = 2; Debug.Log("[LootTest] " + CorpseLoot.SelfTest(1)); }
            else if (_lootStep == 2 && _t >= 6f) { _lootStep = 3; Debug.Log("[LootTest] " + CorpseLoot.SelfTest(2)); }
            else if (_lootStep == 3 && _t >= 70f) { _lootStep = 4; Debug.Log($"[LootTest] через 70 с трупов в мире: {CorpseLoot.Count}"); }
        }
    }
}
