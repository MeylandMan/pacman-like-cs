namespace PacmanClone;

/// <summary>Espace de dessin logique commun à tous les écrans (mis à l'échelle par la fenêtre).</summary>
public static class Display
{
    public const int HudHeight = 36;

    public static Size BaseSize => new(Maze.PixelWidth, Maze.PixelHeight + HudHeight);
}
