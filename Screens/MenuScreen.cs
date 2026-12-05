namespace PacmanClone.Screens;

public sealed class MenuScreen : IScreen
{
    private static readonly string[] Items = ["JOUER", "CLASSEMENT", "PARAMÈTRES", "QUITTER"];

    private readonly IScreenHost _host;
    private int _selected;

    public MenuScreen(IScreenHost host) => _host = host;

    public void Update() { }

    public void OnKeyDown(Keys key)
    {
        switch (key)
        {
            case Keys.Up or Keys.W: _selected = (_selected + Items.Length - 1) % Items.Length; break;
            case Keys.Down or Keys.S: _selected = (_selected + 1) % Items.Length; break;
            case Keys.Enter or Keys.Space: Activate(); break;
        }
    }

    private void Activate()
    {
        switch (_selected)
        {
            case 0: _host.Navigate(new PlayScreen(_host)); break;
            case 1: _host.Navigate(new LeaderboardScreen(_host)); break;
            case 2: _host.ShowSettings(); break;
            case 3: _host.Quit(); break;
        }
    }

    public void Draw(Graphics g)
    {
        Ui.DrawCentered(g, "PACMAN", Ui.Title, Brushes.Yellow, 70, 80);
        Ui.DrawCentered(g, $"Joueur : {_host.Settings.PlayerName}", Ui.Body, Brushes.Gray, 160, 30);

        for (int i = 0; i < Items.Length; i++)
        {
            bool selected = i == _selected;
            string text = selected ? $"> {Items[i]} <" : Items[i];
            Ui.DrawCentered(g, text, Ui.Heading, selected ? Brushes.Yellow : Brushes.White, 240 + i * 52, 40);
        }

        Ui.DrawCentered(g, "HAUT / BAS : choisir   ENTRÉE : valider", Ui.Small, Brushes.Gray, Display.BaseSize.Height - 40, 20);
    }
}
