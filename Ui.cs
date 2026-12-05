namespace PacmanClone;

/// <summary>Polices et formats de texte partagés. Ils vivent aussi longtemps que l'application.</summary>
public static class Ui
{
    // Tailles en pixels pour rester cohérent avec l'espace logique, quel que soit le DPI.
    public static readonly Font Title = new("Consolas", 56f, FontStyle.Bold, GraphicsUnit.Pixel);
    public static readonly Font Heading = new("Consolas", 26f, FontStyle.Bold, GraphicsUnit.Pixel);
    public static readonly Font Body = new("Consolas", 20f, FontStyle.Bold, GraphicsUnit.Pixel);
    public static readonly Font Small = new("Consolas", 14f, FontStyle.Bold, GraphicsUnit.Pixel);

    public static readonly StringFormat Center = new() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
    public static readonly StringFormat LeftMiddle = new() { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };

    /// <summary>Texte centré horizontalement dans la largeur de l'écran, dans une bande de hauteur donnée.</summary>
    public static void DrawCentered(Graphics g, string text, Font font, Brush brush, float y, float height) =>
        g.DrawString(text, font, brush, new RectangleF(0, y, Display.BaseSize.Width, height), Center);
}
