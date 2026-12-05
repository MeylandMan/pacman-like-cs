using PacmanClone.Data;

namespace PacmanClone.Screens;

/// <summary>Un écran de l'application (menu, partie, classement...). Dessine dans l'espace de <see cref="Display"/>.</summary>
public interface IScreen
{
    /// <summary>Un tick de logique à 60 Hz.</summary>
    void Update();

    void Draw(Graphics g);

    void OnKeyDown(Keys key);
}

/// <summary>Ce que la fenêtre offre aux écrans : navigation, réglages et accès aux scores.</summary>
public interface IScreenHost
{
    AppSettings Settings { get; }
    ScoreRepository Scores { get; }

    /// <summary>Remplace l'écran courant (l'ancien est libéré s'il est IDisposable).</summary>
    void Navigate(IScreen screen);

    /// <summary>Ouvre la fenêtre des paramètres et enregistre les changements si le joueur valide.</summary>
    void ShowSettings();

    void Quit();
}
