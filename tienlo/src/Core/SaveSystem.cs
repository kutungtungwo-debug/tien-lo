using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
using TienLo.Gameplay;

namespace TienLo.Core;

public sealed class SaveData
{
    public string DaoHao { get; set; } = "Lâm Phong";
    public string HeroName { get; set; } = "Bang Y Han Bang Nam";
    public string HeroSpritePath { get; set; } = "res://assets/sprites/heroes/hero-y-bang-y-han-bang-nam.png";
    public string SectName { get; set; } = "Thanh Vân Kiếm Tông";
    public string PathName { get; set; } = "Kiếm Tu";
    public int Floor { get; set; } = 1;
    public int Level { get; set; } = 1;
    public int Exp { get; set; }
    public int RealmIndex { get; set; }
    public int TuVi { get; set; }
    public Dictionary<string, int> Inventory { get; set; } = new();
}

/// <summary>
/// Saves and loads player cultivation progress to user://save.json.
/// </summary>
public static class SaveSystem
{
    private const string SavePath = "user://save.json";

    public static bool HasSave() => FileAccess.FileExists(SavePath);

    public static void SaveGame(PlayerController player, int floor)
    {
        if (player == null) return;

        var data = new SaveData
        {
            DaoHao = PlayerBuildConfig.DaoHao,
            HeroName = PlayerBuildConfig.HeroName,
            HeroSpritePath = PlayerBuildConfig.HeroSpritePath,
            SectName = PlayerBuildConfig.SectName,
            PathName = PlayerBuildConfig.PathName,
            Floor = Math.Max(1, floor),
            Level = player.Cultivation?.Level ?? 1,
            Exp = player.Cultivation?.Exp ?? 0,
            RealmIndex = player.Cultivation?.CurrentRealmIndex ?? 0,
            TuVi = player.Cultivation?.TuVi ?? 0,
            Inventory = player.Inventory != null
                ? new Dictionary<string, int>(player.Inventory.Items)
                : new Dictionary<string, int>()
        };

        using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Write);
        file.StoreString(JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
        GD.Print("[SaveSystem] Đã lưu tiến trình tu luyện!");
    }

    public static SaveData? LoadGame()
    {
        if (!HasSave()) return null;

        using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Read);
        try
        {
            return JsonSerializer.Deserialize<SaveData>(file.GetAsText());
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[SaveSystem] Lỗi đọc save: {ex.Message}");
            return null;
        }
    }
}
