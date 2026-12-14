using UnityEngine;

/// <summary>
/// Скрытые флаги запуска для самопроверки систем Agent B без ввода с клавиатуры:
///   -loottest   — трупы и обыск по F (B-17);
///   -haggletest — торг и «Продать всё» без еды (B-18).
/// Без флагов компонент не создаётся. Результаты — строки [LootTest], [HaggleTest] в Player.log.
/// </summary>
public class DebugHooks : MonoBehaviour
{
    private static DebugHooks _instance;
    private static bool _loot, _haggle;
    private float _t;
    private int _lootStep, _haggleStep;

    // Перенос героя с «удержанием» над землёй, пока под ним не появится коллайдер чанка
    private static bool _holding;
    private static Vector3 _holdPos;
    private static float _holdLeft;

    public static void Ensure()
    {
        if (_instance != null) return;
        foreach (var arg in System.Environment.GetCommandLineArgs())
        {
            if (arg == "-loottest") _loot = true;
            else if (arg == "-haggletest") _haggle = true;
        }
        if (!_loot && !_haggle) return;
        _instance = new GameObject("DebugHooks").AddComponent<DebugHooks>();
    }

    /// <summary>
    /// Перенести героя в точку (ноги на groundPos.y). Прямая установка позиции не годится:
    /// CharacterController откатывает её к старой позе, а вдали от старта коллайдер чанка
    /// строится не сразу — герой проваливается. Поэтому герой держится над землёй до 5 с.
    /// </summary>
    public static void MovePlayer(Vector3 groundPos)
    {
        if (GameObject.Find("Player") == null) return;
        _holdPos = groundPos + Vector3.up * 1.2f;
        _holdLeft = 5f;
        _holding = true;
        Hold();
    }

    private static void Hold()
    {
        var player = GameObject.Find("Player");
        if (player == null) { _holding = false; return; }
        player.transform.position = _holdPos;
        Physics.SyncTransforms();

        RaycastHit hit;
        if (Physics.Raycast(_holdPos + Vector3.up * 0.5f, Vector3.down, out hit, 4f))
            _holding = false; // земля под ногами есть
    }

    private void Update()
    {
        _t += Time.deltaTime;

        if (_holding)
        {
            Hold();
            _holdLeft -= Time.deltaTime;
            if (_holdLeft <= 0f) _holding = false;
        }

        if (_loot)
        {
            // Шаги: 2 с — трупы у героя, 4 с — обыск и повторный обыск, 6 с — лимит трупов,
            // 70 с — первые трупы отлежали 60 с и ушли
            if (_lootStep == 0 && _t >= 2f) { _lootStep = 1; Debug.Log("[LootTest] " + CorpseLoot.SelfTest(0)); }
            else if (_lootStep == 1 && _t >= 4f) { _lootStep = 2; Debug.Log("[LootTest] " + CorpseLoot.SelfTest(1)); }
            else if (_lootStep == 2 && _t >= 6f) { _lootStep = 3; Debug.Log("[LootTest] " + CorpseLoot.SelfTest(2)); }
            else if (_lootStep == 3 && _t >= 70f) { _lootStep = 4; Debug.Log($"[LootTest] через 70 с трупов в мире: {CorpseLoot.Count}"); }
        }

        if (_haggle && _haggleStep == 0 && _t >= 2.5f)
        {
            _haggleStep = 1;
            Trader.SelfTest();
        }
    }
}
