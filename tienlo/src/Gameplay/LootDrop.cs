using Godot;

namespace TienLo.Gameplay;

/// <summary>
/// Ground pickup for EXP orbs or cultivation materials dropped by enemies / harvested on the map.
/// </summary>
public partial class LootDrop : Area2D
{
    public enum LootKind { Exp, Material }

    [Export] public LootKind Kind = LootKind.Exp;
    [Export] public int ExpAmount = 20;
    [Export] public string ItemId = string.Empty;
    [Export] public int ItemCount = 1;
    [Export] public float MagnetRange = 130f;
    [Export] public float MagnetSpeed = 320f;

    private Node2D? _targetPlayer;

    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;
        var sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
        if (sprite != null)
        {
            string texPath = Kind == LootKind.Exp
                ? "res://assets/sprites/pickup-linh-quang.png"
                : "res://assets/sprites/pickup-hoa-tinh-thach.png";
            sprite.Texture = GD.Load<Texture2D>(texPath);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_targetPlayer == null || !IsInstanceValid(_targetPlayer))
            _targetPlayer = GetTree().GetFirstNodeInGroup("player") as Node2D;

        if (_targetPlayer == null) return;

        float dist = GlobalPosition.DistanceTo(_targetPlayer.GlobalPosition);
        if (dist <= MagnetRange)
        {
            Vector2 dir = (_targetPlayer.GlobalPosition - GlobalPosition).Normalized();
            GlobalPosition += dir * MagnetSpeed * (float)delta;
        }
    }

    private void OnBodyEntered(Node2D body)
    {
        if (!body.IsInGroup("player") || body is not PlayerController player) return;

        if (Kind == LootKind.Exp)
            player.Cultivation?.AddExp(ExpAmount);
        else if (!string.IsNullOrEmpty(ItemId))
            player.Inventory?.AddItem(ItemId, ItemCount);

        QueueFree();
    }
}
