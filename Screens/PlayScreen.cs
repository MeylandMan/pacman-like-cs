namespace PacmanClone.Screens;

public sealed class PlayScreen : IScreen, IDisposable
{
    private readonly IScreenHost _host;
    private readonly Game _game = new();
    private readonly GameRenderer _renderer;

    public PlayScreen(IScreenHost host)
    {
        _host = host;
        _renderer = new GameRenderer(_game.Maze);
    }

    public void Update() => _game.Update();

    public void Draw(Graphics g) => _renderer.Draw(g, _game);

    public void OnKeyDown(Keys key)
    {
        switch (key)
        {
            case Keys.Up or Keys.W: _game.SetDirection(Direction.Up); break;
            case Keys.Down or Keys.S: _game.SetDirection(Direction.Down); break;
            case Keys.Left or Keys.A: _game.SetDirection(Direction.Left); break;
            case Keys.Right or Keys.D: _game.SetDirection(Direction.Right); break;
            case Keys.Enter or Keys.Space: _game.Confirm(); break;
            case Keys.P: _game.TogglePause(); break;
            case Keys.Escape: _host.Quit(); break;
        }
    }

    public void Dispose() => _renderer.Dispose();
}
