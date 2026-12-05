namespace PacmanClone;

public enum GameState { Ready, Playing, Dying, GameOver, Won }

/// <summary>Logique pure du jeu, sans aucune dépendance à WinForms. Update() = 1 tick à 60 Hz.</summary>
public sealed class Game
{
    public const int DyingTicks = 90;
    public const int FrightenedTotalTicks = 480;

    private const int ReadyTicks = 120;
    private const int StartingLives = 3;
    private const int DotScore = 10;
    private const int PelletScore = 50;
    private const int GhostScore = 200; // doublé à chaque fantôme mangé sur la même super-gomme
    private const int MaxGhostCombo = 4;

    private static readonly Color[] GhostColors = [Color.Red, Color.HotPink, Color.Cyan, Color.Orange];
    private static readonly double[] GhostChase = [0.9, 0.7, 0.5, 0.3];
    private static readonly int[] GhostRelease = [0, 180, 420, 660];

    private readonly Random _rng = new();
    private readonly List<Ghost> _ghosts = [];
    private int _ghostCombo;

    public Maze Maze { get; private set; } = new();
    public Player Player { get; } = new();
    public IReadOnlyList<Ghost> Ghosts => _ghosts;

    public GameState State { get; private set; }
    public bool IsPaused { get; private set; }
    public int Score { get; private set; }
    public int Lives { get; private set; }
    public int FrightenedLeft { get; private set; }
    public int Ticks { get; private set; }
    public int StateTimer { get; private set; }

    public float DyingProgress => 1f - (float)StateTimer / DyingTicks;

    public Game()
    {
        var spawns = new List<Point> { Maze.FirstGhostSpawn };
        spawns.AddRange(Maze.HouseSpawns);

        for (int i = 0; i < spawns.Count; i++)
        {
            _ghosts.Add(new Ghost(
                GhostColors[i], spawns[i], startsInHouse: i > 0,
                GhostChase[i], GhostRelease[i], _rng));
        }

        NewGame();
    }

    public void SetDirection(Direction dir) => Player.Desired = dir;

    public void TogglePause()
    {
        if (State is GameState.Playing or GameState.Ready) IsPaused = !IsPaused;
    }

    /// <summary>Entrée : rejouer après une défaite, ou passer au niveau suivant après une victoire.</summary>
    public void Confirm()
    {
        if (State == GameState.GameOver) NewGame();
        else if (State == GameState.Won) NewLevel();
    }

    public void Update()
    {
        if (IsPaused) return;
        Ticks++;

        switch (State)
        {
            case GameState.Ready:
                if (--StateTimer <= 0) State = GameState.Playing;
                break;
            case GameState.Playing:
                UpdatePlaying();
                break;
            case GameState.Dying:
                if (--StateTimer <= 0)
                {
                    if (Lives > 0) ResetActors();
                    else State = GameState.GameOver;
                }
                break;
        }
    }

    private void NewGame()
    {
        Score = 0;
        Lives = StartingLives;
        NewLevel();
    }

    private void NewLevel()
    {
        Maze = new Maze();
        ResetActors();
    }

    private void ResetActors()
    {
        Player.PlaceAt(Maze.PlayerSpawn);
        Player.Desired = Direction.None;
        foreach (var ghost in _ghosts) ghost.Reset();

        FrightenedLeft = 0;
        State = GameState.Ready;
        StateTimer = ReadyTicks;
    }

    private void UpdatePlaying()
    {
        Player.Update(Maze);
        if (Player.AtCenter) EatAtPlayerTile();

        foreach (var ghost in _ghosts) ghost.Update(Maze, Player);

        if (FrightenedLeft > 0 && --FrightenedLeft == 0)
        {
            foreach (var ghost in _ghosts) ghost.Frightened = false;
        }

        if (CheckGhostCollisions()) return;

        if (Maze.DotsRemaining == 0) State = GameState.Won;
    }

    private void EatAtPlayerTile()
    {
        switch (Maze.Eat(Player.Col, Player.Row))
        {
            case Tile.Dot:
                Score += DotScore;
                break;
            case Tile.Pellet:
                Score += PelletScore;
                FrightenedLeft = FrightenedTotalTicks;
                _ghostCombo = 0;
                foreach (var ghost in _ghosts) ghost.Frighten();
                break;
        }
    }

    /// <summary>Renvoie true si Pacman a été touché.</summary>
    private bool CheckGhostCollisions()
    {
        const int hitDistance = Maze.TileSize * 3 / 4;

        foreach (var ghost in _ghosts)
        {
            int dx = ghost.X - Player.X, dy = ghost.Y - Player.Y;
            if (dx * dx + dy * dy >= hitDistance * hitDistance) continue;

            if (ghost.Frightened)
            {
                _ghostCombo = Math.Min(_ghostCombo + 1, MaxGhostCombo);
                Score += GhostScore << (_ghostCombo - 1);
                ghost.SendHome(Maze.HouseCenter);
            }
            else
            {
                Lives--;
                State = GameState.Dying;
                StateTimer = DyingTicks;
                return true;
            }
        }

        return false;
    }
}
