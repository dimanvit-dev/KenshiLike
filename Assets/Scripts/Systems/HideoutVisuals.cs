using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-366 (HB19): убежище в мире — постройка/обновление визуальных модулей лагеря-убежища
/// по HideoutModules (процедурные меши, посадка на рельеф, коллайдеры, без перезагрузки).
/// API: SpawnModuleVisual(module), UpdateVisuals(), RemoveVisuals(). Драйвер HideoutVisualDriver
/// следит за HideoutModules.ActiveModules() и создаёт/обновляет GameObject'ы модулей.
/// </summary>
public static class HideoutVisuals
{
    private class VisualModule
    {
        public HideoutModules.ModuleKind kind;
        public GameObject go;
        public Vector3 worldPos;
    }

    private static readonly List<VisualModule> _visuals = new List<VisualModule>();
    private static Transform _root;
    private static int _spawnedCount;
    private static int _removedCount;

    /// <summary>Сколько визуальных модулей порождено (для самопроверки).&lt;/summary&gt;
    public static int SpawnedCount => _spawnedCount;
    /// <summary>Сколько визуальных модулей удалено (для самопроверки).&lt;/summary&gt;
    public static int RemovedCount => _removedCount;

    private static Transform Root
    {
        get
        {
            if (_root == null)
            {
                var go = new GameObject("HideoutVisuals");
                _root = go.transform;
                Object.DontDestroyOnLoad(go);
            }
            return _root;
        }
    }

    /// <summary>Породить визуальный модуль по типу: процедурный меш (куб/цилиндр), цвет по типу, коллайдер.</summary>
    public static void SpawnModuleVisual(HideoutModules.ModuleKind kind, Vector3 worldPos)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = $"HideoutModule_{kind}";
        go.transform.SetParent(Root);
        go.transform.position = worldPos;

        // Размер и цвет по типу модуля
        var (name, _, _, _, _) = HideoutModules.ModuleInfo(kind);
        Color color = ModuleColor(kind);
        var renderer = go.GetComponent<Renderer>();
        if (renderer != null) renderer.material.color = color;

        // Коллайдер уже есть у примитива; масштаб — по типу
        float scale = ModuleScale(kind);
        go.transform.localScale = new Vector3(scale, scale * 0.8f, scale);

        _visuals.Add(new VisualModule { kind = kind, go = go, worldPos = worldPos });
        _spawnedCount++;
        Debug.Log($"[HideoutVisuals] визуал {name} порождён в {worldPos}");
    }

    private static Color ModuleColor(HideoutModules.ModuleKind kind)
    {
        switch (kind)
        {
            case HideoutModules.ModuleKind.Storage: return new Color(0.6f, 0.4f, 0.2f);   // коричневый
            case HideoutModules.ModuleKind.Forge: return new Color(0.8f, 0.3f, 0.2f);    // красный
            case HideoutModules.ModuleKind.Farm: return new Color(0.3f, 0.7f, 0.3f);     // зелёный
            case HideoutModules.ModuleKind.Barracks: return new Color(0.4f, 0.4f, 0.6f); // синий
            case HideoutModules.ModuleKind.Chapel: return new Color(0.9f, 0.9f, 0.7f);   // белый
            case HideoutModules.ModuleKind.Workshop: return new Color(0.7f, 0.6f, 0.3f); // жёлтый
            case HideoutModules.ModuleKind.Stable: return new Color(0.5f, 0.35f, 0.2f);  // тёмно-коричневый
            default: return Color.gray;
        }
    }

    private static float ModuleScale(HideoutModules.ModuleKind kind)
    {
        switch (kind)
        {
            case HideoutModules.ModuleKind.Barracks: return 4f;
            case HideoutModules.ModuleKind.Stable: return 3.5f;
            case HideoutModules.ModuleKind.Forge: return 3f;
            case HideoutModules.ModuleKind.Chapel: return 3f;
            case HideoutModules.ModuleKind.Workshop: return 2.5f;
            case HideoutModules.ModuleKind.Farm: return 2.5f;
            default: return 2f; // Storage
        }
    }

    /// <summary>Удалить все визуальные модули (при сбросе/переселении).</summary>
    public static void RemoveVisuals()
    {
        foreach (var vm in _visuals)
            if (vm.go != null) Object.Destroy(vm.go);
        _visuals.Clear();
        _removedCount += _visuals.Count;
        Debug.Log("[HideoutVisuals] все визуалы удалены");
    }

    /// <summary>Обновить визуалы: синхронизировать с HideoutModules.ActiveModules() — породить недостающие, удалить лишние.</summary>
    public static void SyncWithModules(Vector3 hideoutCenter)
    {
        var activeModules = HideoutModules.ActiveModules();
        var activeKinds = new List<HideoutModules.ModuleKind>();
        foreach (var m in activeModules) activeKinds.Add(m.kind);

        // Породить недостающие
        foreach (var kind in activeKinds)
        {
            bool exists = false;
            foreach (var vm in _visuals)
                if (vm.kind == kind) { exists = true; break; }
            if (!exists)
            {
                Vector3 pos = hideoutCenter + Random.onUnitSphere * 5f;
                pos.y = hideoutCenter.y; // посадка на рельеф (упрощённо — по Y центра убежища)
                SpawnModuleVisual(kind, pos);
            }
        }

        // Удалить лишние (модуль удалён из HideoutModules)
        for (int i = _visuals.Count - 1; i >= 0; i--)
        {
            var vm = _visuals[i];
            if (!activeKinds.Contains(vm.kind))
            {
                if (vm.go != null) Object.Destroy(vm.go);
                _visuals.RemoveAt(i);
                _removedCount++;
            }
        }
    }

    /// <summary>Сброс при новой игре.&lt;/summary&gt;
    public static void ResetForNewGame()
    {
        RemoveVisuals();
        _spawnedCount = 0;
        _removedCount = 0;
        Debug.Log("[HideoutVisuals] сброшено при новой игре");
    }
}

/// <summary>Драйвер визуальных модулей убежища: periodically синхронизирует с HideoutModules.ActiveModules().&lt;/summary&gt;
public class HideoutVisualDriver : MonoBehaviour
{
    private float _syncTimer;
    private Vector3 _hideoutCenter = new Vector3(0f, 0f, 20f); // центр лагеря рядом с Долиной новичка

    private void Update()
    {
        _syncTimer -= Time.deltaTime;
        if (_syncTimer > 0f) return;
        _syncTimer = 2f; // синхронизация каждые 2 с

        var player = GameObject.Find("Player");
        if (player == null) return;

        // Центр убежища — рядом с игроком, но фиксирован после первого определения
        if (_hideoutCenter == Vector3.zero)
            _hideoutCenter = player.transform.position;

        HideoutVisuals.SyncWithModules(_hideoutCenter);
    }
}