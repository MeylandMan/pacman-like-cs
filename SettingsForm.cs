using PacmanClone.Data;

namespace PacmanClone;

/// <summary>Boîte de dialogue des paramètres : nom du joueur et connexion MySQL.</summary>
public sealed class SettingsForm : Form
{
    private readonly AppSettings _settings;

    private readonly TextBox _name = new() { MaxLength = AppSettings.MaxNameLength, Width = 220 };
    private readonly TextBox _host = new() { Width = 220 };
    private readonly NumericUpDown _port = new() { Minimum = 1, Maximum = 65535, Width = 80 };
    private readonly TextBox _user = new() { Width = 220 };
    private readonly TextBox _password = new() { UseSystemPasswordChar = true, Width = 220 };
    private readonly Button _test = new() { Text = "Tester la connexion", AutoSize = true };
    private readonly Label _status = new() { AutoSize = true, MaximumSize = new Size(320, 0) };

    public SettingsForm(AppSettings settings)
    {
        _settings = settings;

        Text = "Paramètres";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        _name.Text = settings.PlayerName;
        _host.Text = settings.DbHost;
        _port.Value = Math.Clamp(settings.DbPort, 1, 65535);
        _user.Text = settings.DbUser;
        _password.Text = settings.DbPassword;

        var ok = new Button { Text = "OK", AutoSize = true };
        var cancel = new Button { Text = "Annuler", AutoSize = true, DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) => Save();
        _test.Click += OnTestClick;
        AcceptButton = ok;
        CancelButton = cancel;

        var table = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Padding = new Padding(12) };
        AddRow(table, "Nom du joueur", _name);
        AddRow(table, "Hôte MySQL", _host);
        AddRow(table, "Port MySQL", _port);
        AddRow(table, "Utilisateur MySQL", _user);
        AddRow(table, "Mot de passe MySQL", _password);
        AddRow(table, "", _test);
        AddRow(table, "", _status);
        AddRow(table, "", new FlowLayoutPanel { AutoSize = true, Controls = { ok, cancel } });
        Controls.Add(table);
    }

    private static void AddRow(TableLayoutPanel table, string label, Control control)
    {
        int row = table.RowCount++;
        table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 12, 6) }, 0, row);
        table.Controls.Add(control, 1, row);
    }

    /// <summary>Lit le formulaire sans toucher aux réglages réels (permet de tester avant d'enregistrer).</summary>
    private AppSettings ReadFields() => new()
    {
        PlayerName = AppSettings.NormalizeName(_name.Text),
        DbHost = _host.Text.Trim(),
        DbPort = (int)_port.Value,
        DbUser = _user.Text.Trim(),
        DbPassword = _password.Text,
    };

    private void Save()
    {
        var fields = ReadFields();
        if (fields.DbHost.Length == 0)
        {
            ShowStatus("L'hôte MySQL est obligatoire.", Color.Firebrick);
            return;
        }

        _settings.CopyFrom(fields);
        DialogResult = DialogResult.OK;
    }

    private async void OnTestClick(object? sender, EventArgs e)
    {
        _test.Enabled = false;
        ShowStatus("Connexion...", SystemColors.ControlText);
        try
        {
            await new ScoreRepository(ReadFields()).PingAsync();
            if (!IsDisposed) ShowStatus("Connexion réussie.", Color.ForestGreen);
        }
        catch (Exception ex)
        {
            if (!IsDisposed) ShowStatus($"Échec : {ex.Message}", Color.Firebrick);
        }
        finally
        {
            if (!IsDisposed) _test.Enabled = true;
        }
    }

    private void ShowStatus(string text, Color color)
    {
        _status.ForeColor = color;
        _status.Text = text;
    }
}
