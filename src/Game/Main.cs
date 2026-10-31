using Godot;
using TienLo.Core;

public partial class Main : Node2D
{
    private const int Cell = 32;
    private LevelMap _map = null!;
    private GridPos _pos = new(1, 1);
    private ColorRect _player = null!;

    public override void _Ready()
    {
        var wall = new bool[10, 8];
        for (int x = 0; x < 10; x++) { wall[x, 0] = true; wall[x, 7] = true; }
        for (int y = 0; y < 8; y++) { wall[0, y] = true; wall[9, y] = true; }
        _map = new LevelMap(wall);

        for (int x = 0; x < 10; x++)
            for (int y = 0; y < 8; y++)
                if (wall[x, y])
                    AddChild(new ColorRect
                    {
                        Color = Colors.Gray,
                        Position = new Vector2(x * Cell, y * Cell),
                        Size = new Vector2(Cell, Cell),
                    });

        _player = new ColorRect { Color = Colors.Gold, Size = new Vector2(Cell, Cell) };
        AddChild(_player);
        Sync();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        MoveDir? dir = null;
        if (e.IsActionPressed("ui_up", true)) dir = MoveDir.Up;
        else if (e.IsActionPressed("ui_down", true)) dir = MoveDir.Down;
        else if (e.IsActionPressed("ui_left", true)) dir = MoveDir.Left;
        else if (e.IsActionPressed("ui_right", true)) dir = MoveDir.Right;

        if (dir is { } d)
        {
            _pos = Movement.Move(_pos, d, _map);
            Sync();
        }
    }

    private void Sync() => _player.Position = new Vector2(_pos.X * Cell, _pos.Y * Cell);
}
