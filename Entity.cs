namespace PacmanClone;

/// <summary>
/// Acteur du jeu. La position est en pixels (coin haut-gauche de sa case) et les vitesses
/// divisent TileSize : l'entité retombe donc exactement au centre des cases pour tourner.
/// </summary>
public abstract class Entity
{
    public int X { get; private set; }
    public int Y { get; private set; }
    public Direction Dir { get; protected set; }

    public bool AtCenter => X % Maze.TileSize == 0 && Y % Maze.TileSize == 0;
    public int Col => (X + Maze.TileSize / 2) / Maze.TileSize % Maze.Cols;
    public int Row => (Y + Maze.TileSize / 2) / Maze.TileSize;

    public void PlaceAt(Point tile)
    {
        X = tile.X * Maze.TileSize;
        Y = tile.Y * Maze.TileSize;
        Dir = Direction.None;
    }

    protected void Move(int speed)
    {
        var (dx, dy) = Dir.Delta();
        int width = Maze.PixelWidth;
        X = ((X + dx * speed) % width + width) % width;
        Y += dy * speed;
    }
}
