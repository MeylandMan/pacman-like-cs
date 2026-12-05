using System.Drawing.Drawing2D;

namespace PacmanClone;

/// <summary>Dessine l'état du jeu. Tout est vectoriel et mis à l'échelle selon la taille de la fenêtre.</summary>
public sealed class GameRenderer : IDisposable
{
    private const int HudHeight = 36;
    private const int T = Maze.TileSize;
    private const int SpriteSize = T - 4;

    public static Size BaseSize => new(Maze.PixelWidth, Maze.PixelHeight + HudHeight);

    private readonly GraphicsPath _walls;
    private readonly Pen _wallPen = new(Color.RoyalBlue, 3f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
    private readonly Font _hudFont = new("Consolas", 14f, FontStyle.Bold);
    private readonly Font _bannerFont = new("Consolas", 18f, FontStyle.Bold);
    private readonly Font _hintFont = new("Consolas", 10f, FontStyle.Bold);
    private readonly StringFormat _centered = new() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
    private readonly Dictionary<Color, SolidBrush> _brushes = [];

    public GameRenderer(Maze maze) => _walls = BuildWallPath(maze);

    public void Draw(Graphics g, Size client, Game game)
    {
        g.Clear(Color.Black);

        var size = BaseSize;
        float scale = Math.Min((float)client.Width / size.Width, (float)client.Height / size.Height);
        g.TranslateTransform((client.Width - size.Width * scale) / 2f, (client.Height - size.Height * scale) / 2f);
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        DrawHud(g, game);

        g.TranslateTransform(0, HudHeight);
        g.DrawPath(_wallPen, _walls);
        DrawTiles(g, game);

        if (game.State != GameState.Dying)
        {
            foreach (var ghost in game.Ghosts) DrawGhost(g, ghost, game);
        }
        DrawPlayer(g, game);
        DrawBanner(g, game);
    }

    private void DrawHud(Graphics g, Game game)
    {
        var textRect = new RectangleF(8, 0, Maze.PixelWidth / 2f, HudHeight);
        g.DrawString($"SCORE {game.Score}", _hudFont, Brush(Color.White), textRect,
            new StringFormat { LineAlignment = StringAlignment.Center });

        for (int i = 0; i < game.Lives; i++)
        {
            float x = Maze.PixelWidth - (i + 1) * (T + 2);
            g.FillPie(Brush(Color.Yellow), x, (HudHeight - SpriteSize) / 2f, SpriteSize, SpriteSize, 30, 300);
        }
    }

    private void DrawTiles(Graphics g, Game game)
    {
        bool pelletVisible = game.Ticks / 15 % 2 == 0;

        for (int row = 0; row < Maze.Rows; row++)
        {
            for (int col = 0; col < Maze.Cols; col++)
            {
                float x = col * T, y = row * T;
                switch (game.Maze.TileAt(col, row))
                {
                    case Tile.Dot:
                        g.FillEllipse(Brush(Color.Moccasin), x + T / 2f - 2, y + T / 2f - 2, 4, 4);
                        break;
                    case Tile.Pellet when pelletVisible:
                        g.FillEllipse(Brush(Color.Moccasin), x + T / 2f - 6, y + T / 2f - 6, 12, 12);
                        break;
                    case Tile.Door:
                        g.FillRectangle(Brush(Color.Pink), x, y + T / 2f - 2, T, 4);
                        break;
                }
            }
        }
    }

    private void DrawPlayer(Graphics g, Game game)
    {
        var player = game.Player;

        float mouth;
        if (game.State == GameState.Dying) mouth = 180f * game.DyingProgress;
        else if (player.Dir == Direction.None) mouth = 20f;
        else mouth = 5f + 35f * (float)Math.Abs(Math.Sin(game.Ticks * 0.25));

        float facing = player.Facing switch
        {
            Direction.Down => 90f,
            Direction.Left => 180f,
            Direction.Up => 270f,
            _ => 0f,
        };

        DrawWrapped(player.X, x =>
            g.FillPie(Brush(Color.Yellow), x + 2, player.Y + 2, SpriteSize, SpriteSize, facing + mouth, 360f - 2 * mouth));
    }

    private void DrawGhost(Graphics g, Ghost ghost, Game game)
    {
        bool flashing = game.FrightenedLeft is > 0 and < 120 && game.Ticks / 12 % 2 == 0;
        var bodyColor = ghost.Frightened ? (flashing ? Color.White : Color.RoyalBlue) : ghost.Color;
        var (dx, dy) = ghost.Dir.Delta();

        DrawWrapped(ghost.X, px =>
        {
            float x = px + 2, y = ghost.Y + 2;
            var body = Brush(bodyColor);

            g.FillPie(body, x, y, SpriteSize, SpriteSize, 180, 180);
            g.FillPolygon(body,
            [
                new PointF(x, y + 10), new PointF(x + SpriteSize, y + 10), new PointF(x + SpriteSize, y + SpriteSize),
                new PointF(x + 15, y + 16), new PointF(x + 10, y + SpriteSize),
                new PointF(x + 5, y + 16), new PointF(x, y + SpriteSize),
            ]);

            if (ghost.Frightened)
            {
                var eyes = Brush(flashing ? Color.Red : Color.White);
                g.FillRectangle(eyes, x + 5, y + 7, 3, 3);
                g.FillRectangle(eyes, x + 12, y + 7, 3, 3);
                return;
            }

            // Les pupilles regardent dans la direction du déplacement.
            foreach (float eyeX in new[] { x + 3f, x + 11f })
            {
                g.FillEllipse(Brush(Color.White), eyeX, y + 5, 6, 7);
                g.FillEllipse(Brush(Color.Navy), eyeX + 1.5f + dx * 1.5f, y + 7.5f + dy * 2f, 3, 3);
            }
        });
    }

    private void DrawBanner(Graphics g, Game game)
    {
        var (text, color, hint) = game.State switch
        {
            _ when game.IsPaused => ("PAUSE", Color.White, "P pour reprendre"),
            GameState.Ready => ("PRÊT !", Color.Yellow, null),
            GameState.GameOver => ("GAME OVER", Color.Red, "Entrée pour rejouer"),
            GameState.Won => ("NIVEAU TERMINÉ", Color.LimeGreen, "Entrée pour continuer"),
            _ => ((string?)null, Color.White, null),
        };
        if (text is null) return;

        var rect = new RectangleF(0, 11 * T, Maze.PixelWidth, T);
        g.FillRectangle(Brush(Color.Black), 0, 11 * T, Maze.PixelWidth, hint is null ? T : T * 2);
        g.DrawString(text, _bannerFont, Brush(color), rect, _centered);

        if (hint is not null)
            g.DrawString(hint, _hintFont, Brush(Color.White), new RectangleF(0, 12 * T, Maze.PixelWidth, T), _centered);
    }

    /// <summary>Dessine le sprite une 2e fois de l'autre côté quand il traverse le tunnel.</summary>
    private static void DrawWrapped(int x, Action<int> draw)
    {
        draw(x);
        if (x > Maze.PixelWidth - T) draw(x - Maze.PixelWidth);
    }

    private SolidBrush Brush(Color color)
    {
        if (!_brushes.TryGetValue(color, out var brush))
            _brushes[color] = brush = new SolidBrush(color);
        return brush;
    }

    /// <summary>Trace un trait sur chaque bord de mur qui touche une case praticable.</summary>
    private static GraphicsPath BuildWallPath(Maze maze)
    {
        var path = new GraphicsPath();
        (int dc, int dr, Func<int, int, (Point, Point)> edge)[] sides =
        [
            (0, -1, (x, y) => (new Point(x, y), new Point(x + T, y))),
            (0, 1, (x, y) => (new Point(x, y + T), new Point(x + T, y + T))),
            (-1, 0, (x, y) => (new Point(x, y), new Point(x, y + T))),
            (1, 0, (x, y) => (new Point(x + T, y), new Point(x + T, y + T))),
        ];

        for (int row = 0; row < Maze.Rows; row++)
        {
            for (int col = 0; col < Maze.Cols; col++)
            {
                if (maze.TileAt(col, row) != Tile.Wall) continue;

                foreach (var (dc, dr, edge) in sides)
                {
                    int nc = col + dc, nr = row + dr;
                    if (nc < 0 || nc >= Maze.Cols || nr < 0 || nr >= Maze.Rows) continue;
                    if (maze.TileAt(nc, nr) == Tile.Wall) continue;

                    var (from, to) = edge(col * T, row * T);
                    path.StartFigure();
                    path.AddLine(from, to);
                }
            }
        }

        return path;
    }

    public void Dispose()
    {
        _walls.Dispose();
        _wallPen.Dispose();
        _hudFont.Dispose();
        _bannerFont.Dispose();
        _hintFont.Dispose();
        _centered.Dispose();
        foreach (var brush in _brushes.Values) brush.Dispose();
    }
}
