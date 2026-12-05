namespace PacmanClone;

public enum Tile { Empty, Wall, Dot, Pellet, Door }

/// <summary>
/// Grille du labyrinthe. Légende : # mur, . gomme, o super-gomme, - porte de la maison,
/// P départ de Pacman, B départ du premier fantôme, G maison des fantômes, espace = vide.
/// </summary>
public sealed class Maze
{
    public const int TileSize = 24;

    private static readonly string[] Layout =
    [
        "###################",
        "#........#........#",
        "#o##.###.#.###.##o#",
        "#.................#",
        "#.##.#.#####.#.##.#",
        "#....#...#...#....#",
        "####.###.#.###.####",
        "####.#...B...#.####",
        "####.#.##-##.#.####",
        " ......#GGG#...... ",
        "####.#.#####.#.####",
        "####.#.......#.####",
        "####.###.#.###.####",
        "#........#........#",
        "#.##.###.#.###.##.#",
        "#o.#.....P.....#.o#",
        "##.#.#.#####.#.#.##",
        "#....#...#...#....#",
        "#.######.#.######.#",
        "#.................#",
        "###################",
    ];

    public static int Cols => Layout[0].Length;
    public static int Rows => Layout.Length;
    public static int PixelWidth => Cols * TileSize;
    public static int PixelHeight => Rows * TileSize;

    private readonly Tile[,] _tiles = new Tile[Cols, Rows];
    private readonly List<Point> _houseSpawns = [];

    public int DotsRemaining { get; private set; }
    public Point PlayerSpawn { get; private set; }
    public Point FirstGhostSpawn { get; private set; }
    public IReadOnlyList<Point> HouseSpawns => _houseSpawns;
    public int DoorCol { get; private set; }
    public int DoorRow { get; private set; }

    /// <summary>Case juste au-dessus de la porte : cible des fantômes qui sortent.</summary>
    public Point HouseExit => new(DoorCol, DoorRow - 1);

    /// <summary>Case juste sous la porte : où réapparaît un fantôme mangé.</summary>
    public Point HouseCenter => new(DoorCol, DoorRow + 1);

    public Maze()
    {
        for (int row = 0; row < Rows; row++)
        {
            for (int col = 0; col < Cols; col++)
            {
                var point = new Point(col, row);
                switch (Layout[row][col])
                {
                    case '#': _tiles[col, row] = Tile.Wall; break;
                    case '.': _tiles[col, row] = Tile.Dot; DotsRemaining++; break;
                    case 'o': _tiles[col, row] = Tile.Pellet; DotsRemaining++; break;
                    case '-': _tiles[col, row] = Tile.Door; DoorCol = col; DoorRow = row; break;
                    case 'P': PlayerSpawn = point; break;
                    case 'B': FirstGhostSpawn = point; break;
                    case 'G': _houseSpawns.Add(point); break;
                }
            }
        }
    }

    /// <summary>Le labyrinthe boucle horizontalement (tunnel) ; hors grille verticale = mur.</summary>
    public Tile TileAt(int col, int row)
    {
        if (row < 0 || row >= Rows) return Tile.Wall;
        col = (col % Cols + Cols) % Cols;
        return _tiles[col, row];
    }

    public bool CanMove(int col, int row, Direction dir, bool allowDoor)
    {
        if (dir == Direction.None) return false;
        var (dx, dy) = dir.Delta();
        var tile = TileAt(col + dx, row + dy);
        return tile != Tile.Wall && (tile != Tile.Door || allowDoor);
    }

    /// <summary>Mange la gomme de la case et renvoie son type (Empty s'il n'y avait rien).</summary>
    public Tile Eat(int col, int row)
    {
        var tile = _tiles[col, row];
        if (tile is not (Tile.Dot or Tile.Pellet)) return Tile.Empty;

        _tiles[col, row] = Tile.Empty;
        DotsRemaining--;
        return tile;
    }
}
