using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace TienLo.Core;

/// <summary>
/// Autoload singleton that loads static JSON data (realms, items, enemies) from res://assets/data/.
/// </summary>
public partial class DataLoader : Node
{
    public static DataLoader? Instance { get; private set; }

    public List<RealmData> Realms { get; private set; } = new();
    public List<HeroData> Heroes { get; private set; } = new();
    public Dictionary<string, ItemData> Items { get; private set; } = new();
    public Dictionary<string, EnemyData> Enemies { get; private set; } = new();

    public override void _EnterTree()
    {
        Instance = this;
        LoadAllData();
    }

    public override void _Ready()
    {
        PilotTelemetry.TrackAppStart();
    }

    public void LoadAllData()
    {
        string abGroup = PilotTelemetry.GetAbGroup();
        string realmsPath = $"res://assets/data/realms_{abGroup}.json";
        if (!FileAccess.FileExists(realmsPath))
            realmsPath = "res://assets/data/realms.json";

        Realms = LoadJsonList<RealmData>(realmsPath);
        Heroes = LoadJsonList<HeroData>("res://assets/data/heroes.json");

        Items.Clear();
        foreach (var item in LoadJsonList<ItemData>("res://assets/data/items.json"))
        {
            if (!string.IsNullOrEmpty(item.Id))
                Items[item.Id] = item;
        }

        Enemies.Clear();
        foreach (var enemy in LoadJsonList<EnemyData>("res://assets/data/enemies.json"))
        {
            if (!string.IsNullOrEmpty(enemy.Id))
                Enemies[enemy.Id] = enemy;
        }

        GD.Print($"[DataLoader] Loaded {Realms.Count} realms, {Items.Count} items, {Enemies.Count} enemies.");
    }

    private static List<T> LoadJsonList<T>(string resPath)
    {
        if (!FileAccess.FileExists(resPath))
        {
            GD.PrintErr($"[DataLoader] Missing file: {resPath}");
            return new List<T>();
        }

        using var file = FileAccess.Open(resPath, FileAccess.ModeFlags.Read);
        string json = file.GetAsText();

        try
        {
            return JsonSerializer.Deserialize<List<T>>(json) ?? new List<T>();
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[DataLoader] Failed to parse {resPath}: {ex.Message}");
            return new List<T>();
        }
    }
}
