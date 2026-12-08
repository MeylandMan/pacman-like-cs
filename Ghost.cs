namespace PacmanClone;

public sealed class Ghost : Entity
{
    private const int Speed = 3;
    private const int NormalSkipEvery = 4;      // 1 tick sur 4 ignoré : ~75 % de la vitesse de Pacman
    private const int FrightenedSkipEvery = 2;  // 1 tick sur 2 ignoré : 50 %
    private const int HomeDelayTicks = 120;

    private readonly Random _rng;
    private readonly Point _spawn;
    private readonly bool _startsInHouse;
    private readonly double _chaseChance;
    private readonly int _releaseDelay;

    private int _waitTicks;
    private int _tick;

    public Color Color { get; }
    public bool Frightened { get; set; }
    public bool IsInHouse { get; private set; }

    /// <param name="chaseChance">Probabilité (0-1) de viser Pacman plutôt que de tourner au hasard.</param>
    public Ghost(Color color, Point spawn, bool startsInHouse, double chaseChance, int releaseDelay, Random rng)
    {
        Color = color;
        _spawn = spawn;
        _startsInHouse = startsInHouse;
        _chaseChance = chaseChance;
        _releaseDelay = releaseDelay;
        _rng = rng;
        Reset();
    }

    public void Reset()
    {
        PlaceAt(_spawn);
        Frightened = false;
        IsInHouse = _startsInHouse;
        _waitTicks = _releaseDelay;
    }

    /// <summary>Renvoie un fantôme mangé dans la maison, où il attend avant de ressortir.</summary>
    public void SendHome(Point houseTile)
    {
        PlaceAt(houseTile);
        Frightened = false;
        IsInHouse = true;
        _waitTicks = HomeDelayTicks;
    }

    public void Frighten()
    {
        Frightened = true;
        if (!IsInHouse) Dir = Dir.Opposite();
    }

    public void Update(Maze maze, Player pacman)
    {
        if (_waitTicks > 0)
        {
            _waitTicks--;
            return;
        }

        int skipEvery = Frightened ? FrightenedSkipEvery : NormalSkipEvery;
        if (++_tick % skipEvery == 0) return;

        if (AtCenter) Dir = ChooseDirection(maze, pacman);
        Move(Speed);

        if (IsInHouse && Row < maze.DoorRow) IsInHouse = false;
    }

    private Direction ChooseDirection(Maze maze, Player pacman)
    {
        var back = Dir.Opposite();
        var options = DirectionExtensions.Cardinals
            .Where(d => d != back && maze.CanMove(Col, Row, d, allowDoor: IsInHouse))
            .ToList();

        if (options.Count == 0) return back; // cul-de-sac : demi-tour
        if (options.Count == 1) return options[0];

        Point? target = null;
        if (IsInHouse)
            target = maze.HouseExit;
        else if (!Frightened && _rng.NextDouble() < _chaseChance)
            target = new Point(pacman.Col, pacman.Row);

        if (target is not { } t) return options[_rng.Next(options.Count)];

        return options.OrderBy(d =>
        {
            var (dx, dy) = d.Delta();
            int ox = Col + dx - t.X, oy = Row + dy - t.Y;
            return ox * ox + oy * oy;
        }).First();
    }
}
