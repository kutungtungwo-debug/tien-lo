using Godot;
using TienLo.Gameplay;

namespace TienLo.UI;

/// <summary>
/// Lightweight radar minimap rendered in _Draw(), centered on the player.
/// </summary>
public partial class MinimapControl : Control
{
	[Export] public float WorldScale = 0.08f;

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	public override void _Draw()
	{
		Vector2 size = Size;
		Vector2 center = size * 0.5f;

		// Background and border
		DrawRect(new Rect2(Vector2.Zero, size), new Color(0.06f, 0.08f, 0.12f, 0.9f), true);
		DrawRect(new Rect2(Vector2.Zero, size), new Color(0.75f, 0.62f, 0.30f, 1.0f), false, 2.0f);

		var player = GetTree().GetFirstNodeInGroup("player") as Node2D;
		if (player == null) return;

		Vector2 playerPos = player.GlobalPosition;

		// Herbs (light green)
		foreach (Node node in GetTree().GetNodesInGroup("herbs"))
		{
			if (node is not Node2D herb) continue;
			Vector2 p = center + (herb.GlobalPosition - playerPos) * WorldScale;
			if (IsInside(p, size))
				DrawCircle(p, 2.2f, new Color(0.35f, 0.95f, 0.45f));
		}

		// Portals (purple)
		foreach (Node node in GetTree().GetNodesInGroup("portals"))
		{
			if (node is not Node2D portal) continue;
			Vector2 p = center + (portal.GlobalPosition - playerPos) * WorldScale;
			if (IsInside(p, size))
				DrawCircle(p, 4.2f, new Color(0.78f, 0.35f, 1.0f));
		}

		// Enemies (red, or larger gold for Elite)
		foreach (Node node in GetTree().GetNodesInGroup("enemies"))
		{
			if (node is not Node2D enemy) continue;
			Vector2 p = center + (enemy.GlobalPosition - playerPos) * WorldScale;
			if (!IsInside(p, size)) continue;

			bool isElite = enemy is EnemyFSM fsm && fsm.IsElite;
			DrawCircle(p, isElite ? 4.2f : 2.6f, isElite ? new Color(1.0f, 0.78f, 0.2f) : new Color(0.95f, 0.28f, 0.28f));
		}

		// Player (bright cyan-green dot at center)
		DrawCircle(center, 3.8f, new Color(0.25f, 0.95f, 0.85f));
	}

	private static bool IsInside(Vector2 p, Vector2 size)
	{
		return p.X >= 4f && p.X <= size.X - 4f && p.Y >= 4f && p.Y <= size.Y - 4f;
	}
}
