namespace PacmanClone;

public enum Direction { None, Up, Down, Left, Right }

public static class DirectionExtensions
{
    public static readonly Direction[] Cardinals =
        [Direction.Up, Direction.Down, Direction.Left, Direction.Right];

    public static (int Dx, int Dy) Delta(this Direction d) => d switch
    {
        Direction.Up => (0, -1),
        Direction.Down => (0, 1),
        Direction.Left => (-1, 0),
        Direction.Right => (1, 0),
        _ => (0, 0),
    };

    public static Direction Opposite(this Direction d) => d switch
    {
        Direction.Up => Direction.Down,
        Direction.Down => Direction.Up,
        Direction.Left => Direction.Right,
        Direction.Right => Direction.Left,
        _ => Direction.None,
    };
}
