using NasControl.Localization;

namespace NasControl.UI;

/// <summary>Small modal prompt for one value (one-off password, 2FA code).</summary>
public sealed class InputDialog : Form
{
    private readonly TextBox _input;

    private InputDialog(string title, string prompt, bool secret)
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var layout = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 1,
            Padding = new Padding(12),
            Dock = DockStyle.Fill,
        };
        layout.Controls.Add(new Label { Text = prompt, AutoSize = true, MaximumSize = new Size(340, 0), Margin = new Padding(3, 3, 3, 8) });
        _input = new TextBox { Width = 340, UseSystemPasswordChar = secret };
        layout.Controls.Add(_input);

        var ok = new Button { Text = L.Ok, DialogResult = DialogResult.OK, AutoSize = true };
        var cancel = new Button { Text = L.Cancel, DialogResult = DialogResult.Cancel, AutoSize = true };
        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 12, 0, 0),
        };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);
        layout.Controls.Add(buttons);

        Controls.Add(layout);
        AcceptButton = ok;
        CancelButton = cancel;
        ResumeLayout(false);
        PerformLayout();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Theme.Apply(this);
    }

    /// <returns>Entered text, or null when cancelled.</returns>
    public static string? Ask(IWin32Window owner, string title, string prompt, bool secret)
    {
        using var dlg = new InputDialog(title, prompt, secret);
        return dlg.ShowDialog(owner) == DialogResult.OK ? dlg._input.Text : null;
    }
}
