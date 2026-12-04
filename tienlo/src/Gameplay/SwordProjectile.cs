using Godot;
using System.Collections.Generic;

namespace TienLo.Gameplay;

/// <summary>
/// Flying sword projectile fired by the player toward the cursor or in an ultimate ring.
/// </summary>
public partial class SwordProjectile : Area2D
{
    [Export] public float Speed = 520f;
    [Export] public float MaxRange = 280f;

    public Vector2 Direction { get; set; } = Vector2.Right;
    public int Damage { get; set; } = 15;
    public int PierceLeft { get; set; } = 1;

    private float _traveled;
    private readonly HashSet<ulong> _hitIds = new();

    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;
        Rotation = Direction.Angle();
    }

    public override void _PhysicsProcess(double delta)
    {
        float step = Speed * (float)delta;
        GlobalPosition += Direction * step;

        _traveled += step;
        if (_traveled >= MaxRange)
            QueueFree();
    }

    private void OnBodyEntered(Node2D body)
    {
        if (!body.IsInGroup("enemies")) return;

        ulong id = body.GetInstanceId();
        if (_hitIds.Contains(id)) return;
        _hitIds.Add(id);

        if (body is EnemyFSM enemy)
        {
            enemy.TakeDamage(Damage);
            if (GetTree().GetFirstNodeInGroup("player") is PlayerController player)
                player.AddRage(12);
        }

        PierceLeft--;
        if (PierceLeft <= 0)
            QueueFree();
    }
}
