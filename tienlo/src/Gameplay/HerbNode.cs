using Godot;

namespace TienLo.Gameplay;

/// <summary>
/// Harvestable spirit herb growing on the map. Touching it collects the material into Inventory.
/// </summary>
public partial class HerbNode : Area2D
{
    [Export] public string ItemId = "linh_thao_1";
    [Export] public int Amount = 1;

    public override void _Ready()
    {
        AddToGroup("herbs");
        BodyEntered += OnBodyEntered;
        var sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
        if (sprite != null && sprite.Texture == null)
            sprite.Texture = GD.Load<Texture2D>("res://assets/sprites/pickup-linh-thao.png");
    }

    private void OnBodyEntered(Node2D body)
    {
        if (!body.IsInGroup("player") || body is not PlayerController player) return;

        player.Inventory?.AddItem(ItemId, Amount);
        QueueFree();
    }
}
