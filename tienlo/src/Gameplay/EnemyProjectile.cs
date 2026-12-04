using Godot;

namespace TienLo.Gameplay;

/// <summary>
/// Ranged projectile fired by ranged monsters (e.g. Thanh Độc Xà).
/// </summary>
public partial class EnemyProjectile : Area2D
{
    [Export] public float Speed = 280f;

    public Vector2 Direction { get; set; } = Vector2.Right;
    public int Damage { get; set; } = 10;
    public float MaxRange { get; set; } = 280f;

    private float _traveled;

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
        if (!body.IsInGroup("player") || body is not PlayerController player) return;

        player.TakeDamage(Damage);
        QueueFree();
    }
}
