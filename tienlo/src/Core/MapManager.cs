using Godot;
using System.Collections.Generic;
using System.Linq;
using TienLo.Gameplay;

namespace TienLo.Core;

/// <summary>
/// Manages procedural map generation, combining enemy pools from the previous two maps,
/// and spawning an Elite Boss every 10 normal monsters defeated.
/// </summary>
public partial class MapManager : Node2D
{
    public static MapManager? Instance { get; private set; }

    [Export] public Node2D? MapContainer;
    [Export] public PlayerController? Player;
    [Export] public PackedScene? EnemyScene;
    [Export] public PackedScene? HerbScene;
    [Export] public PackedScene? PortalScene;

    [Export(PropertyHint.File, "*.tscn")] public string FirstMapPath = "res://scenes/maps/Map1_NgoaiVi.tscn";

    [Signal] public delegate void MapChangedEventHandler(string mapName);
    [Signal] public delegate void KillProgressChangedEventHandler(int currentKillsInCycle, int killsPerElite);
    [Signal] public delegate void EliteSpawnedEventHandler();

    public const int KillsPerElite = 10;

    public int CurrentFloor { get; private set; }
    public int TotalNormalKills { get; private set; }
    public string CurrentMapName { get; private set; } = string.Empty;

    private List<string> _prevFloorPool1 = new();
    private List<string> _prevFloorPool2 = new();
    private List<string> _currentFloorPool = new();

    public override void _EnterTree()
    {
        Instance = this;
    }

    public override void _Ready()
    {
        MapContainer ??= GetNodeOrNull<Node2D>("MapContainer");
        Player ??= GetNodeOrNull<PlayerController>("Player");

        EnemyScene ??= GD.Load<PackedScene>("res://scenes/Enemy.tscn");
        HerbScene ??= GD.Load<PackedScene>("res://scenes/HerbNode.tscn");
        PortalScene ??= GD.Load<PackedScene>("res://scenes/MapPortal.tscn");

        if (PlayerBuildConfig.PendingLoadSave != null)
        {
            var save = PlayerBuildConfig.PendingLoadSave;
            PlayerBuildConfig.PendingLoadSave = null;
            CurrentFloor = Mathf.Max(0, save.Floor - 1);
            Player?.Cultivation?.LoadState(save.Level, save.Exp, save.RealmIndex, save.TuVi);
            if (Player?.Inventory != null)
            {
                foreach (var kv in save.Inventory)
                    Player.Inventory.AddItem(kv.Key, kv.Value);
            }
        }

        CallDeferred(MethodName.GoToNextFloor);
    }

    public void GoToNextFloor()
    {
        if (MapContainer == null || EnemyScene == null || HerbScene == null || PortalScene == null)
        {
            GD.PrintErr("[MapManager] Missing MapContainer or required PackedScenes.");
            return;
        }

        foreach (Node child in MapContainer.GetChildren())
            child.QueueFree();

        CurrentFloor++;
        List<string> nextPool = BuildEnemyPoolForFloor(CurrentFloor);

        _prevFloorPool2 = new List<string>(_prevFloorPool1);
        _prevFloorPool1 = new List<string>(_currentFloorPool);
        _currentFloorPool = nextPool;

        var (mapRoot, themeName, spawnPos, _) = ProceduralMapGenerator.GenerateFloor(
            CurrentFloor,
            _currentFloorPool,
            EnemyScene,
            HerbScene,
            PortalScene);

        MapContainer.AddChild(mapRoot);

        if (Player != null)
            Player.GlobalPosition = spawnPos;

        CurrentMapName = $"Tầng {CurrentFloor} - {themeName}";
        PilotTelemetry.TrackFloorEnter(PlayerBuildConfig.HeroName, PlayerBuildConfig.SectName, CurrentFloor);
        EmitSignal(SignalName.MapChanged, CurrentMapName);
        EmitSignal(SignalName.KillProgressChanged, TotalNormalKills % KillsPerElite, KillsPerElite);
        GD.Print($"[MapManager] {CurrentMapName} | Quái: {string.Join(", ", _currentFloorPool)}");
    }

    /// <summary>
    /// Floor 1: yeu_soi. Floor 2: doc_xa + yeu_soi.
    /// Floor N >= 3: Combines enemy pools from Floor N-1 and Floor N-2 (plus hac_quy unlocked from Floor 3+).
    /// </summary>
    private List<string> BuildEnemyPoolForFloor(int floor)
    {
        if (floor == 1)
            return new List<string> { "yeu_soi" };

        if (floor == 2)
            return new List<string> { "doc_xa", "yeu_soi" };

        var combined = _currentFloorPool.Union(_prevFloorPool1).Distinct().ToList();
        if (floor == 3 && !combined.Contains("hac_quy"))
            combined.Add("hac_quy");

        return combined;
    }

    public void NotifyEnemyKilled(bool wasElite)
    {
        if (wasElite) return;

        TotalNormalKills++;
        int progress = TotalNormalKills % KillsPerElite;
        EmitSignal(SignalName.KillProgressChanged, progress, KillsPerElite);

        if (progress == 0)
            CallDeferred(MethodName.SpawnEliteBoss);
    }

    private void SpawnEliteBoss()
    {
        if (MapContainer == null || EnemyScene == null || Player == null) return;

        Node2D? activeMap = MapContainer.GetChildCount() > 0 ? MapContainer.GetChild(0) as Node2D : null;
        if (activeMap == null) return;

        string eliteId = _currentFloorPool.Count > 0
            ? _currentFloorPool[GD.RandRange(0, _currentFloorPool.Count - 1)]
            : "hac_quy";

        float angle = (float)GD.RandRange(0, Mathf.Tau);
        Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 220f;

        var elite = EnemyScene.Instantiate<EnemyFSM>();
        elite.Position = Player.GlobalPosition + offset;
        elite.ConfigureSpawn(eliteId, CurrentFloor, isElite: true);
        activeMap.AddChild(elite);

        EmitSignal(SignalName.EliteSpawned);
        GD.Print($"[MapManager] Đã diệt 10 quái thường -> Triệu hồi Boss Tinh Anh ({eliteId})!");
    }

    public void ChangeMap(string mapScenePath, string spawnNodeName = "SpawnPoint")
    {
        if (MapContainer == null) return;

        foreach (Node child in MapContainer.GetChildren())
            child.QueueFree();

        var packed = GD.Load<PackedScene>(mapScenePath);
        if (packed == null) return;

        Node mapInstance = packed.Instantiate();
        MapContainer.AddChild(mapInstance);

        if (Player != null)
        {
            var spawn = mapInstance.GetNodeOrNull<Node2D>(spawnNodeName)
                        ?? mapInstance.GetNodeOrNull<Node2D>("SpawnPoint");
            Player.GlobalPosition = spawn != null ? spawn.GlobalPosition : Vector2.Zero;
        }

        CurrentMapName = mapInstance.Name;
        EmitSignal(SignalName.MapChanged, CurrentMapName);
    }
}
