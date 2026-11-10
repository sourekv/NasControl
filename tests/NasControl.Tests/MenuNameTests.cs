using NasControl.UI;
using Xunit;

namespace NasControl.Tests;

/// <summary>Station names shown in menu items ("Power on "name"").</summary>
public class MenuNameTests
{
    [Fact]
    public void ShortNameIsKept() => Assert.Equal("diskstationz", MainForm.MenuName("diskstationz"));

    [Fact]
    public void AmpersandIsNotAMnemonic() => Assert.Equal("A && B", MainForm.MenuName("A & B"));

    [Fact]
    public void LongNameIsShortened()
    {
        var name = MainForm.MenuName(new string('x', 50));
        Assert.Equal(MainForm.MenuNameMaxLength, name.Length);
        Assert.EndsWith("…", name);
    }

    [Fact]
    public void NameAtTheLimitIsKept()
    {
        var name = new string('x', MainForm.MenuNameMaxLength);
        Assert.Equal(name, MainForm.MenuName(name));
    }
}
