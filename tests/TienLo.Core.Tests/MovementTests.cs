using TienLo.Core;
using Xunit;

public class MovementTests
{
    private static LevelMap Map()
    {
        var wall = new bool[3, 3];
        wall[1, 0] = true;
        return new LevelMap(wall);
    }

    [Fact]
    public void Move_into_wall_keeps_position()
    {
        var p = Movement.Move(new GridPos(0, 0), MoveDir.Right, Map());
        Assert.Equal(new GridPos(0, 0), p);
    }

    [Fact]
    public void Move_into_free_cell_changes_position()
    {
        var p = Movement.Move(new GridPos(0, 0), MoveDir.Down, Map());
        Assert.Equal(new GridPos(0, 1), p);
    }

    [Fact]
    public void Move_out_of_bounds_keeps_position()
    {
        var p = Movement.Move(new GridPos(0, 0), MoveDir.Up, Map());
        Assert.Equal(new GridPos(0, 0), p);
    }
}
