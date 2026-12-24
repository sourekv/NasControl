using System.Windows;
using NasControl.Localization;
using NasControl.Models;
using NasControl.ViewModels;

namespace NasControl.Views;

/// <summary>Questions and messages of <see cref="MainViewModel"/>, shown over the main window.</summary>
public sealed class Dialogs(Window owner) : IDialogs
{
    public bool Confirm(string caption, string text, string action) =>
        MessageDialog.Ask(owner, caption, null, text, action, L.Cancel, actionIsDefault: false);

    public bool OfferUpdate(string heading, string text) =>
        MessageDialog.Ask(owner, L.UpdateCaption, heading, text, L.UpdateOpenPage, L.UpdateLater, actionIsDefault: true);

    public void Inform(string caption, string text) => MessageDialog.Inform(owner, caption, text);
    public void Warn(string text) => MessageDialog.Inform(owner, L.WarningCaption, text);
    public void Error(string text) => MessageDialog.Inform(owner, L.ErrorCaption, text);

    public NasStation? EditStation(NasStation? station)
    {
        var dialog = new StationDialog(station) { Owner = owner };
        return dialog.ShowDialog() == true ? dialog.Result : null;
    }

    public string? Ask(string title, string prompt, bool secret) => InputDialog.Ask(owner, title, prompt, secret);
}
