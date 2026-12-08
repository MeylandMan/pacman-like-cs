using PacmanClone.Data;

namespace PacmanClone;

/// <summary>Boîte de dialogue des paramètres : nom du joueur.</summary>
public sealed class SettingsForm : Form
{
    private readonly AppSettings _settings;

    private readonly TextBox _name = new() { MaxLength = AppSettings.MaxNameLength, Width = 220 };

    public SettingsForm(AppSettings settings)
    {
        _settings = settings;

        Text = "Paramètres";
        Font = SystemFonts.MessageBoxFont;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        _name.Text = settings.PlayerName;

        var ok = new Button { Text = "OK", AutoSize = true };
        var cancel = new Button { Text = "Annuler", AutoSize = true, DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) => Save();
        AcceptButton = ok;
        CancelButton = cancel;

        var table = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Padding = new Padding(12) };
        AddRow(table, "Nom du joueur", _name);
        AddRow(table, "", new FlowLayoutPanel { AutoSize = true, Controls = { ok, cancel } });
        Controls.Add(table);
    }

    private static void AddRow(TableLayoutPanel table, string label, Control control)
    {
        int row = table.RowCount++;
        table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 12, 6) }, 0, row);
        table.Controls.Add(control, 1, row);
    }

    private void Save()
    {
        _settings.PlayerName = AppSettings.NormalizeName(_name.Text);
        DialogResult = DialogResult.OK;
    }
}
