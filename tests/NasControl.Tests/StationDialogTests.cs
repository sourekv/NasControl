using System.Windows;
using System.Windows.Controls;
using NasControl.Models;
using NasControl.Services;
using NasControl.Views;
using Xunit;

namespace NasControl.Tests;

/// <summary>The station dialog, driven through its controls without showing it.</summary>
public class StationDialogTests
{
    private static NasStation Station(string? password) => new()
    {
        Name = "Test",
        Host = "10.0.0.19",
        UserName = "admin",
        ProtectedPassword = password is null ? "" : PasswordProtector.Protect(password),
    };

    private static T Find<T>(StationDialog dialog, string name) where T : class => (T)dialog.FindName(name);
    private static PasswordBox Password(StationDialog d) => Find<PasswordBox>(d, "PasswordBox");
    private static CheckBox Clear(StationDialog d) => Find<CheckBox>(d, "ClearBox");

    private static void With(NasStation? station, Action<StationDialog> test) => WpfHost.Run(() => test(new StationDialog(station)));

    [Fact]
    public void StoredPassword_ShowsMask_AndIsKeptWhenUntouched() => With(Station("secret"), d =>
    {
        Assert.Equal(8, Password(d).Password.Length);
        Assert.True(d.TrySave());
        Assert.Equal("secret", PasswordProtector.Unprotect(d.Result.ProtectedPassword));
    });

    [Fact]
    public void TypingReplacesStoredPassword() => With(Station("secret"), d =>
    {
        Password(d).Password = "new-pass";
        Assert.True(d.TrySave());
        Assert.Equal("new-pass", PasswordProtector.Unprotect(d.Result.ProtectedPassword));
    });

    [Fact]
    public void EmptiedField_KeepsStoredPassword() => With(Station("secret"), d =>
    {
        Password(d).Password = "";
        Assert.True(d.TrySave());
        Assert.Equal("secret", PasswordProtector.Unprotect(d.Result.ProtectedPassword));
    });

    [Fact]
    public void DeleteCheckbox_ClearsMaskAndRemovesPassword() => With(Station("secret"), d =>
    {
        Clear(d).IsChecked = true;
        Assert.Equal("", Password(d).Password);
        Assert.False(Password(d).IsEnabled);
        Assert.True(d.TrySave());
        Assert.Equal("", d.Result.ProtectedPassword);
    });

    [Fact]
    public void UncheckingDelete_RestoresMask() => With(Station("secret"), d =>
    {
        Clear(d).IsChecked = true;
        Clear(d).IsChecked = false;
        Assert.Equal(8, Password(d).Password.Length);
        Assert.True(d.TrySave());
        Assert.Equal("secret", PasswordProtector.Unprotect(d.Result.ProtectedPassword));
    });

    [Fact]
    public void NoStoredPassword_EmptyFieldWithoutDeleteCheckbox() => With(Station(null), d =>
    {
        Assert.Equal("", Password(d).Password);
        Assert.Equal(Visibility.Collapsed, Clear(d).Visibility);
        Password(d).Password = "first";
        Assert.True(d.TrySave());
        Assert.Equal("first", PasswordProtector.Unprotect(d.Result.ProtectedPassword));
    });

    [Fact]
    public void ValidFieldsAreSavedNormalized() => With(null, d =>
    {
        Find<TextBox>(d, "NameBox").Text = " Office ";
        Find<TextBox>(d, "HostBox").Text = "nas.local";
        Find<TextBox>(d, "MacBox").Text = "001132abcdef";
        Find<TextBox>(d, "BroadcastBox").Text = "";
        Assert.True(d.TrySave());
        Assert.Equal("Office", d.Result.Name);
        Assert.Equal(5001, d.Result.Port);
        Assert.Equal("00:11:32:AB:CD:EF", d.Result.Mac);
        Assert.Equal("255.255.255.255", d.Result.BroadcastAddress);
    });

    [Theory]
    [InlineData("NameBox", "")]
    [InlineData("HostBox", "")]
    [InlineData("HostBox", "http://nas")]
    [InlineData("PortBox", "0")]
    [InlineData("PortBox", "65536")]
    [InlineData("PortBox", "abc")]
    [InlineData("MacBox", "00:11")]
    [InlineData("BroadcastBox", "::1")]
    public void InvalidFieldIsReported(string box, string text) => With(Station(null), d =>
    {
        Find<TextBox>(d, box).Text = text;
        Assert.False(d.TrySave());
        Assert.Equal(Visibility.Visible, Find<TextBlock>(d, "ErrorText").Visibility);
    });
}
