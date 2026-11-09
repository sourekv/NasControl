using NasControl.Localization;
using NasControl.Models;
using NasControl.Services;
using NasControl.UI;
using Xunit;

namespace NasControl.Tests;

/// <summary>Password field behaviour of the station dialog, driven through its controls.</summary>
public class StationEditFormTests
{
    private static NasStation Station(string? password) => new()
    {
        Name = "Test",
        Host = "10.0.0.19",
        UserName = "admin",
        ProtectedPassword = password is null ? "" : PasswordProtector.Protect(password),
    };

    /// <summary>WinForms wants an STA thread.</summary>
    private static void RunSta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error is not null)
            throw new Xunit.Sdk.XunitException(error.ToString());
    }

    private static IEnumerable<Control> All(Control root) =>
        root.Controls.Cast<Control>().SelectMany(c => new[] { c }.Concat(All(c)));

    private static TextBox PasswordBox(Form f) => All(f).OfType<TextBox>().Single(t => t.UseSystemPasswordChar);
    private static CheckBox? ClearBox(Form f) => All(f).OfType<CheckBox>().SingleOrDefault(c => c.Text == L.ClearPassword);
    private static void Save(Form f) => All(f).OfType<Button>().Single(b => b.Text == L.Save).PerformClick();

    /// <summary>Buttons only click on a visible form, so show it off-screen.</summary>
    private static StationEditForm Open(NasStation station)
    {
        var form = new StationEditForm(station)
        {
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-20000, -20000),
        };
        form.Show();
        Application.DoEvents();
        return form;
    }

    [Fact]
    public void StoredPassword_ShowsMask_AndIsKeptWhenUntouched()
    {
        RunSta(() =>
        {
            var station = Station("secret");
            using var form = Open(station);
            Assert.Equal(8, PasswordBox(form).Text.Length);
            Save(form);
            Assert.Equal(DialogResult.OK, form.DialogResult);
            Assert.Equal("secret", PasswordProtector.Unprotect(form.Result.ProtectedPassword));
        });
    }

    [Fact]
    public void TypingReplacesStoredPassword()
    {
        RunSta(() =>
        {
            using var form = Open(Station("secret"));
            PasswordBox(form).Text = "new-pass";
            Save(form);
            Assert.Equal("new-pass", PasswordProtector.Unprotect(form.Result.ProtectedPassword));
        });
    }

    [Fact]
    public void EmptiedField_KeepsStoredPassword()
    {
        RunSta(() =>
        {
            using var form = Open(Station("secret"));
            PasswordBox(form).Text = "";
            Save(form);
            Assert.Equal("secret", PasswordProtector.Unprotect(form.Result.ProtectedPassword));
        });
    }

    [Fact]
    public void DeleteCheckbox_ClearsMaskAndRemovesPassword()
    {
        RunSta(() =>
        {
            using var form = Open(Station("secret"));
            var box = PasswordBox(form);
            ClearBox(form)!.Checked = true;
            Assert.Equal("", box.Text);
            Assert.False(box.Enabled);
            Save(form);
            Assert.Equal("", form.Result.ProtectedPassword);
        });
    }

    [Fact]
    public void UncheckingDelete_RestoresMask()
    {
        RunSta(() =>
        {
            using var form = Open(Station("secret"));
            var clear = ClearBox(form)!;
            clear.Checked = true;
            clear.Checked = false;
            Assert.Equal(8, PasswordBox(form).Text.Length);
            Save(form);
            Assert.Equal("secret", PasswordProtector.Unprotect(form.Result.ProtectedPassword));
        });
    }

    [Fact]
    public void NoStoredPassword_EmptyFieldWithoutDeleteCheckbox()
    {
        RunSta(() =>
        {
            using var form = Open(Station(null));
            Assert.Equal("", PasswordBox(form).Text);
            Assert.Null(ClearBox(form));
            PasswordBox(form).Text = "first";
            Save(form);
            Assert.Equal("first", PasswordProtector.Unprotect(form.Result.ProtectedPassword));
        });
    }
}
