using System.Diagnostics;
using System.Drawing.Drawing2D;
using PacmanClone.Data;
using PacmanClone.Screens;

namespace PacmanClone;

/// <summary>Fenêtre principale : boucle à 60 Hz, mise à l'échelle, et délégation à l'écran courant.</summary>
public sealed class GameForm : Form, IScreenHost
{
    private const double StepMs = 1000.0 / 60;
    private const double MaxFrameMs = 250; // évite la "spirale de la mort" après un gel de la fenêtre

    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 10 };
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    private IScreen _screen;
    private double _lastMs;
    private double _accumulatorMs;

    public AppSettings Settings { get; } = SettingsStore.Load();
    public ScoreRepository Scores { get; }

    public GameForm()
    {
        Text = "Pacman";
        BackColor = Color.Black;
        DoubleBuffered = true;
        ResizeRedraw = true;

        float dpiScale = DeviceDpi / 96f;
        var baseSize = Display.BaseSize;
        ClientSize = new Size((int)(baseSize.Width * 1.25f * dpiScale), (int)(baseSize.Height * 1.25f * dpiScale));
        StartPosition = FormStartPosition.CenterScreen;

        Scores = new ScoreRepository(Settings);
        _screen = new MenuScreen(this);

        _timer.Tick += (_, _) => Tick();
        _timer.Start();
    }

    public void Navigate(IScreen screen)
    {
        var previous = _screen;
        _screen = screen;
        (previous as IDisposable)?.Dispose();
    }

    public void ShowSettings()
    {
        using var dialog = new SettingsForm(Settings);
        if (dialog.ShowDialog(this) == DialogResult.OK) SettingsStore.Save(Settings);
    }

    public void Quit() => Close();

    private void Tick()
    {
        double now = _clock.Elapsed.TotalMilliseconds;
        _accumulatorMs += Math.Min(now - _lastMs, MaxFrameMs);
        _lastMs = now;

        while (_accumulatorMs >= StepMs)
        {
            _screen.Update();
            _accumulatorMs -= StepMs;
        }

        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Color.Black);

        var size = Display.BaseSize;
        float scale = Math.Min((float)ClientSize.Width / size.Width, (float)ClientSize.Height / size.Height);
        g.TranslateTransform((ClientSize.Width - size.Width * scale) / 2f, (ClientSize.Height - size.Height * scale) / 2f);
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        _screen.Draw(g);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        _screen.OnKeyDown(e.KeyCode);
        e.Handled = true;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timer.Dispose();
        (_screen as IDisposable)?.Dispose();
        base.OnFormClosed(e);
    }
}
