using System.Diagnostics;

namespace PacmanClone;

public sealed class GameForm : Form
{
    private const double StepMs = 1000.0 / 60;
    private const double MaxFrameMs = 250; // évite la "spirale de la mort" après un gel de la fenêtre

    private readonly Game _game = new();
    private readonly GameRenderer _renderer;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 10 };
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    private double _lastMs;
    private double _accumulatorMs;

    public GameForm()
    {
        Text = "Pacman";
        BackColor = Color.Black;
        DoubleBuffered = true;
        ResizeRedraw = true;

        float dpiScale = DeviceDpi / 96f;
        var baseSize = GameRenderer.BaseSize;
        ClientSize = new Size((int)(baseSize.Width * 1.25f * dpiScale), (int)(baseSize.Height * 1.25f * dpiScale));
        StartPosition = FormStartPosition.CenterScreen;

        _renderer = new GameRenderer(_game.Maze);
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
    }

    private void Tick()
    {
        double now = _clock.Elapsed.TotalMilliseconds;
        _accumulatorMs += Math.Min(now - _lastMs, MaxFrameMs);
        _lastMs = now;

        while (_accumulatorMs >= StepMs)
        {
            _game.Update();
            _accumulatorMs -= StepMs;
        }

        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e) => _renderer.Draw(e.Graphics, ClientSize, _game);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Up or Keys.W: _game.SetDirection(Direction.Up); break;
            case Keys.Down or Keys.S: _game.SetDirection(Direction.Down); break;
            case Keys.Left or Keys.A: _game.SetDirection(Direction.Left); break;
            case Keys.Right or Keys.D: _game.SetDirection(Direction.Right); break;
            case Keys.Enter or Keys.Space: _game.Confirm(); break;
            case Keys.P: _game.TogglePause(); break;
            case Keys.Escape: Close(); break;
            default: base.OnKeyDown(e); return;
        }

        e.Handled = true;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timer.Dispose();
        _renderer.Dispose();
        base.OnFormClosed(e);
    }
}
