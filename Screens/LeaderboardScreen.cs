using PacmanClone.Data;

namespace PacmanClone.Screens;

/// <summary>
/// Classement des meilleurs scores. Avec un score final (après la mort), il l'enregistre d'abord,
/// puis affiche la position du joueur, surlignée dans le top ou ajoutée sous la liste s'il en est absent.
/// </summary>
public sealed class LeaderboardScreen : IScreen
{
    private const int TopCount = 10;
    private const float RowsTop = 130;
    private const float RowHeight = 28;

    private static readonly SolidBrush HighlightBrush = new(Color.FromArgb(70, Color.Gold));

    private enum LoadState { Loading, Loaded, Failed }

    private readonly IScreenHost _host;
    private readonly int? _finalScore;
    private readonly string _playerName;

    private LoadState _state = LoadState.Loading;
    private IReadOnlyList<ScoreEntry> _top = [];
    private SavedScore? _saved;
    private PlayerRank? _rank;
    private int _ticks;

    /// <param name="finalScore">Score à enregistrer (mode "fin de partie"), ou null pour simplement consulter.</param>
    public LeaderboardScreen(IScreenHost host, int? finalScore = null)
    {
        _host = host;
        _finalScore = finalScore;
        _playerName = host.Settings.PlayerName;
        _ = LoadAsync();
    }

    private bool IsResultMode => _finalScore is not null;

    private async Task LoadAsync()
    {
        try
        {
            if (_finalScore is > 0)
            {
                _saved = await _host.Scores.SaveScoreAsync(_playerName, _finalScore.Value);
                _rank = await _host.Scores.GetRankAsync(_saved.Id);
            }

            _top = await _host.Scores.GetTopAsync(TopCount);
            _state = LoadState.Loaded;
        }
        catch (Exception)
        {
            // Base injoignable (XAMPP éteint, mauvais réglages...) : l'écran l'indique, sans faire planter le jeu.
            _state = LoadState.Failed;
        }
    }

    public void Update() => _ticks++;

    public void OnKeyDown(Keys key)
    {
        switch (key)
        {
            case Keys.R when IsResultMode:
                _host.Navigate(new PlayScreen(_host));
                break;
            case Keys.Enter or Keys.Space or Keys.Escape:
                _host.Navigate(new MenuScreen(_host));
                break;
        }
    }

    public void Draw(Graphics g)
    {
        if (IsResultMode)
        {
            Ui.DrawCentered(g, "PARTIE TERMINÉE", Ui.Heading, Brushes.Red, 20, 36);
            DrawScoreLine(g);
        }
        else
        {
            Ui.DrawCentered(g, "CLASSEMENT", Ui.Heading, Brushes.Yellow, 30, 40);
        }

        switch (_state)
        {
            case LoadState.Loading:
                Ui.DrawCentered(g, "Chargement" + new string('.', _ticks / 20 % 4), Ui.Body, Brushes.White, 240, 30);
                break;
            case LoadState.Failed:
                Ui.DrawCentered(g, "Base de données indisponible", Ui.Body, Brushes.OrangeRed, 220, 30);
                Ui.DrawCentered(g, "Vérifiez que MySQL est lancé dans XAMPP", Ui.Small, Brushes.White, 256, 20);
                Ui.DrawCentered(g, "et que les paramètres sont corrects.", Ui.Small, Brushes.White, 276, 20);
                break;
            case LoadState.Loaded:
                DrawRows(g);
                break;
        }

        string hint = IsResultMode ? "R : rejouer   ENTRÉE : menu" : "ENTRÉE / ÉCHAP : retour";
        Ui.DrawCentered(g, hint, Ui.Small, Brushes.Gray, Display.BaseSize.Height - 40, 20);
    }

    /// <summary>Score de la partie, avec le meilleur score conservé en base une fois connu.</summary>
    private void DrawScoreLine(Graphics g)
    {
        string text = $"SCORE {_finalScore}";
        var brush = Brushes.White;

        if (_saved is { IsNewBest: true })
        {
            text += " - NOUVEAU RECORD !";
            brush = Brushes.Gold;
        }
        else if (_saved is { } saved)
        {
            text += $" (MEILLEUR : {saved.BestScore})";
        }

        Ui.DrawCentered(g, text, Ui.Body, brush, 56, 26);
    }

    private void DrawRows(Graphics g)
    {
        if (_rank is { } rank)
        {
            Ui.DrawCentered(g, $"VOUS ÊTES #{rank.Position} SUR {rank.Total}", Ui.Body, Brushes.Yellow, 86, 30);
        }
        else if (IsResultMode)
        {
            Ui.DrawCentered(g, "Aucun score enregistré", Ui.Body, Brushes.Gray, 86, 30);
        }

        if (_top.Count == 0)
        {
            Ui.DrawCentered(g, "Aucun score. Soyez le premier !", Ui.Body, Brushes.White, 240, 30);
            return;
        }

        for (int i = 0; i < _top.Count; i++)
        {
            var entry = _top[i];
            DrawRow(g, RowsTop + i * RowHeight, i + 1, entry.PlayerName, entry.Score, entry.Id == _saved?.Id);
        }

        // Le joueur est hors du top : sa ligne est ajoutée sous la liste.
        if (_rank is { } r && r.Position > TopCount && _saved is { } saved)
        {
            float y = RowsTop + _top.Count * RowHeight;
            Ui.DrawCentered(g, "...", Ui.Body, Brushes.Gray, y, 20);
            DrawRow(g, y + 22, r.Position, _playerName, saved.BestScore, highlight: true);
        }
    }

    private static void DrawRow(Graphics g, float y, int position, string name, int score, bool highlight)
    {
        if (highlight) g.FillRectangle(HighlightBrush, 40, y, Display.BaseSize.Width - 80, RowHeight - 2);

        string text = $"{position,3}. {name,-16} {score,7}";
        Ui.DrawCentered(g, text, Ui.Body, highlight ? Brushes.Yellow : Brushes.White, y, RowHeight);
    }
}
