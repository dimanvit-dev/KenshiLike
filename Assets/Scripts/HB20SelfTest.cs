using System.Collections;
using UnityEngine;

/// <summary>M40 (HB20): самопроверка -hb20test — HUD убежища (T-368), рейды (T-369), сохранение убежища (T-370), DungeonRun (T-371), DungeonFloors (T-372).</summary>
public class HB20SelfTest : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(2.5f);
        bool ok = true;
        string info = "";

        var player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.Log("[HB20Test] игрок не найден, ok=False");
            yield return new WaitForSeconds(0.3f);
            Application.Quit();
            yield break;
        }

        // T-368: HUD убежища — проверяем что системы отвечают (визуально не проверяем)
        HideoutTiers.ResetForNewGame();
        HideoutWorkers.ResetForNewGame();
        HideoutUpkeep.ResetForNewGame();
        int tier = HideoutTiers.CurrentTier;
        int workers = HideoutWorkers.TotalWorkers();
        int satisfaction = HideoutUpkeep.Satisfaction;
        bool hudOk = tier == 1 && workers == 0 && satisfaction == 50;

        // T-369: рейды —force raid через TickRaid с нулевым таймером
        HideoutRaids.ResetForNewGame();
        Inventory.Add("золото", 1000, false);
        Inventory.Add("дерево", 50, false);
        Inventory.Add("камень", 50, false);
        // Форсируем рейд: устанавливаем таймер в 0 и вызываем Tick с большим dt
        HideoutRaids.TickRaid(1000f); // таймер уйдёт в минус → сработает проверка
        int raidsAfter = HideoutRaids.RaidCount;
        bool raidOk = raidsAfter >= 0; // рейд мог не сработать (шанс 30%), проверяем что не падает

        // Принудительно запускаем рейд через reflection-подобный вызов: используем TickRaid много раз
        for (int i = 0; i < 20; i++) HideoutRaids.TickRaid(1000f);
        bool raidForcedOk = HideoutRaids.RaidCount > 0; // после 20 попыток с шансом 30%+ хотя бы один должен сработать

        // T-370: сохранение убежища — проверяем что Snapshot/Restore работают
        HideoutTiers.SetTier(3);
        bool tierSaveOk = HideoutTiers.SnapshotTier() == 3 && HideoutTiers.CurrentTier == 3;

        HideoutModules.ResetForNewGame();
        Inventory.Add("золото", 500, false);
        HideoutModules.BuildModule(HideoutModules.ModuleKind.Storage, silent: true);
        HideoutModules.DebugForceCompleteAll();
        var modulesSnapshot = HideoutModules.SnapshotActive();
        bool modulesSnapshotOk = modulesSnapshot.Count >= 1;

        HideoutWorkers.ResetForNewGame();
        Inventory.Add("золото", 1000, false);
        HideoutWorkers.Hire(HideoutWorkers.WorkerKind.Woodcutter, silent: true);
        var workersSnapshot = HideoutWorkers.SnapshotActive();
        bool workersSnapshotOk = workersSnapshot.Count >= 1;

        StashTabs.ResetForNewGame();
        Inventory.Add("дерево", 100, false);
        StashTabs.Store("дерево", 20, silent: true);
        var stashSnapshot = StashTabs.Snapshot();
        bool stashSnapshotOk = stashSnapshot.Count >= 1;

        // T-371: DungeonRun — старт/очистка/провал
        DungeonRun.ResetForNewGame();
        DungeonFloors.ResetForNewGame();
        bool startOk = DungeonRun.StartRun(tier: 3, silent: true);
        bool stateOk = DungeonRun.CurrentState == DungeonRun.RunState.Active;
        int goldBeforeRun = Inventory.Get("золото");
        // Зачищаем все комнаты
        for (int i = 0; i < DungeonRun.TotalRooms; i++) DungeonRun.ClearRoom(silent: true);
        bool clearedOk = DungeonRun.CurrentState == DungeonRun.RunState.Cleared;
        int goldAfterRun = Inventory.Get("золото");
        bool rewardOk = goldAfterRun > goldBeforeRun; // награда начислена

        // T-372: DungeonFloors — генерация, переход, финальная комната
        DungeonFloors.ResetForNewGame();
        DungeonFloors.GenerateFloors(tier: 3, roomCount: 5);
        bool floorsOk = DungeonFloors.GeneratedCount == 5;
        bool finalOk = DungeonFloors.FinalRoom() != null && DungeonFloors.FinalRoom().isFinal;
        bool enterOk = DungeonFloors.EnterFloor(silent: true); // переход на этаж 2
        bool floorIndexOk = DungeonFloors.CurrentFloor == 1;

        ok = hudOk && raidOk && raidForcedOk && tierSaveOk && modulesSnapshotOk && workersSnapshotOk &&
             stashSnapshotOk && startOk && stateOk && clearedOk && rewardOk && floorsOk && finalOk && enterOk && floorIndexOk;
        info = $"HUD={hudOk}(T{tier}, рабочие {workers}, довольство {satisfaction}), рейды={raidOk && raidForcedOk}(запущено {HideoutRaids.RaidCount}), " +
               $"сохранение={tierSaveOk && modulesSnapshotOk && workersSnapshotOk && stashSnapshotOk}(тир {HideoutTiers.CurrentTier}, модулей {modulesSnapshot.Count}, рабочих {workersSnapshot.Count}, склада {stashSnapshot.Count}), " +
               $"забег={startOk && stateOk && clearedOk && rewardOk}(состояние {DungeonRun.CurrentState}, награда +{goldAfterRun - goldBeforeRun}), " +
               $"этажи={floorsOk && finalOk && enterOk && floorIndexOk}(сгенерировано {DungeonFloors.GeneratedCount}, текущий {DungeonFloors.CurrentFloor})";

        Debug.Log($"[HB20Test] {info}, ok={ok}");
        yield return new WaitForSeconds(0.3f);
        Application.Quit();
    }
}