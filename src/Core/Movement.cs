namespace TienLo.Core;

public enum MoveDir { Up, Down, Left, Right }

public readonly record struct GridPos(int X, int Y);

public sealed class LevelMap
{
    private readonly bool[,] _wall;
    public int Width { get; }
    public int Height { get; }

    public LevelMap(bool[,] wall)
    {
        _wall = wall;
        Width = wall.GetLength(0);
        Height = wall.GetLength(1);
    }

    public bool IsWalkable(GridPos p) =>
        p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height && !_wall[p.X, p.Y];
}

public static class Movement
{
    public static GridPos Move(GridPos position, MoveDir dir, LevelMap map)
    {
        var next = dir switch
        {
            MoveDir.Up => position with { Y = position.Y - 1 },
            MoveDir.Down => position with { Y = position.Y + 1 },
            MoveDir.Left => position with { X = position.X - 1 },
            _ => position with { X = position.X + 1 },
        };
        return map.IsWalkable(next) ? next : position;
    }
}
