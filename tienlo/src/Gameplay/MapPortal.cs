using Godot;
using TienLo.Core;

namespace TienLo.Gameplay;

/// <summary>
/// Portal Area2D that transitions the player to the next procedural floor (or a specific map scene).
/// </summary>
public partial class MapPortal : Area2D
{
    [Export] public bool GoToNextProceduralFloor = true;
    [Export(PropertyHint.File, "*.tscn")] public string TargetMapPath = string.Empty;
    [Export] public string TargetSpawnName = "SpawnPoint";
    [Export] public int RequiredRealmIndex = 0;

    private bool _triggered;

    public override void _Ready()
    {
        AddToGroup("portals");
        BodyEntered += OnBodyEntered;
        var sprite = GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
        if (sprite != null && (sprite.SpriteFrames == null || !sprite.SpriteFrames.HasAnimation("default") || sprite.SpriteFrames.GetFrameCount("default") == 0))
        {
            sprite.SpriteFrames = SpriteSheetHelper.BuildPixelFxSpriteFrames(
                "res://assets/vfx/arcane/portal/portal.json",
                "res://assets/vfx/arcane/portal/portal.png",
                "default", true, 24.0);
            sprite.Play("default");
        }
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_triggered || !body.IsInGroup("player")) return;

        if (body is PlayerController player && player.Cultivation != null)
        {
            if (player.Cultivation.CurrentRealmIndex < RequiredRealmIndex)
            {
                GD.Print("[MapPortal] Cần đạt cảnh giới cao hơn để vào khu vực này!");
                return;
            }
        }

        _triggered = true;
        if (GoToNextProceduralFloor || string.IsNullOrEmpty(TargetMapPath))
            MapManager.Instance?.CallDeferred(MapManager.MethodName.GoToNextFloor);
        else
            MapManager.Instance?.CallDeferred(MapManager.MethodName.ChangeMap, TargetMapPath, TargetSpawnName);
    }
}
