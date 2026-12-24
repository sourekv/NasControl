using NasControl.Localization;
using NasControl.Models;
using NasControl.Services;
using NasControl.ViewModels;
using Xunit;

namespace NasControl.Tests;

/// <summary>What the single power button of a card does in every state.</summary>
public class StationViewModelTests
{
    private static readonly DateTime Now = new(2026, 12, 24, 10, 0, 0);

    private static StationViewModel Card(NasState state)
    {
        var card = new StationViewModel(new NasStation { Name = "nas" }, _ => Task.CompletedTask, _ => { }, _ => { });
        card.ApplyProbe(new ProbeResult(state), Now);
        return card;
    }

    [Theory]
    [InlineData(NasState.Unknown, false, StationLight.Unknown)]
    [InlineData(NasState.Running, true, StationLight.Running)]
    [InlineData(NasState.Transitional, false, StationLight.Changing)]
    [InlineData(NasState.Off, true, StationLight.Off)]
    public void ButtonIsUsableOnlyWhenRunningOrOff(NasState state, bool usable, StationLight light)
    {
        var card = Card(state);
        Assert.Equal(usable, card.CanPower);
        Assert.Equal(light, card.Light);
        Assert.Equal(state == NasState.Running, card.IsOn);
        Assert.Equal(!usable ? L.PowerWait : card.IsOn ? L.Shutdown : L.Wake, card.PowerText);
    }

    [Fact]
    public void Waking_LastsUntilTheStationRuns()
    {
        var card = Card(NasState.Off);
        card.BeginAction(StationActivity.Waking);
        card.ActionSent(Now);
        card.ApplyProbe(new ProbeResult(NasState.Off), Now.AddSeconds(15));
        Assert.False(card.CanPower);
        card.ApplyProbe(new ProbeResult(NasState.Transitional), Now.AddSeconds(60));
        Assert.Equal(L.BusyWaking, card.StateText);
        card.ApplyProbe(new ProbeResult(NasState.Running), Now.AddSeconds(90));
        Assert.True(card.IsOn);
        Assert.True(card.CanPower);
    }

    [Fact]
    public void ShuttingDown_LastsUntilTheStationIsOff()
    {
        var card = Card(NasState.Running);
        card.BeginAction(StationActivity.ShuttingDown);
        card.ActionSent(Now);
        card.ApplyProbe(new ProbeResult(NasState.Running), Now.AddSeconds(15));
        Assert.False(card.CanPower);
        Assert.False(card.IsOn);
        card.ApplyProbe(new ProbeResult(NasState.Off), Now.AddSeconds(60));
        Assert.Equal(StationActivity.None, card.Activity);
        Assert.Equal(L.Wake, card.PowerText);
    }

    [Fact]
    public void NoReaction_ReleasesTheButtonAfterTheTimeout()
    {
        var card = Card(NasState.Off);
        card.BeginAction(StationActivity.Waking);
        card.ActionSent(Now);
        card.ApplyProbe(new ProbeResult(NasState.Off), Now + StationViewModel.ReactionTimeout);
        Assert.True(card.CanPower);
    }

    [Fact]
    public void ProbeDoesNotEndAnActionThatIsStillBeingSent()
    {
        var card = Card(NasState.Running);
        card.BeginAction(StationActivity.ShuttingDown);
        card.ApplyProbe(new ProbeResult(NasState.Off), Now.AddHours(1));
        Assert.Equal(StationActivity.ShuttingDown, card.Activity);
        Assert.False(card.EditCommand.CanExecute(null));
    }

    [Fact]
    public void FailedActionGivesTheButtonBack()
    {
        var card = Card(NasState.Running);
        card.BeginAction(StationActivity.ShuttingDown);
        card.ActionFailed();
        Assert.True(card.CanPower);
    }
}
