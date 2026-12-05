namespace PacmanClone.Screens;

public sealed class PlayScreen : IScreen, IDisposable
{
    private const int GameOverDelayTicks = 120; // laisse voir la bannière "PARTIE TERMINÉE" avant le classement

    private readonly IScreenHost _host;
    private readonly Game _game = new();
    private readonly GameRenderer _renderer;

    private int _highScore;
    private int _gameOverTicks;

    public PlayScreen(IScreenHost host)
    {
        _host = host;
        _renderer = new GameRenderer(_game.Maze);
        _ = LoadHighScoreAsync();
    }

    private async Task LoadHighScoreAsync()
    {
        try
        {
            _highScore = await _host.Scores.GetBestScoreAsync();
        }
        catch (Exception)
        {
            // Base injoignable : on joue quand même, le high score reste à 0.
        }
    }

    public void Update()
    {
        _game.Update();

        if (_game.State == GameState.GameOver && ++_gameOverTicks >= GameOverDelayTicks)
            _host.Navigate(new LeaderboardScreen(_host, _game.Score));
    }

    public void Draw(Graphics g) => _renderer.Draw(g, _game, _highScore);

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
            case Keys.Escape: _host.Navigate(new MenuScreen(_host)); break;
        }
    }

    public void Dispose() => _renderer.Dispose();
}
