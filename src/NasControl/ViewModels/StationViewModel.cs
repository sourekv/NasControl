using System.Windows.Input;
using System.Windows.Media.Imaging;
using NasControl.Localization;
using NasControl.Models;
using NasControl.Services;

namespace NasControl.ViewModels;

public enum StationActivity { None, Waking, ShuttingDown }

/// <summary>Colour of the state dot.</summary>
public enum StationLight { Unknown, Running, Changing, Off }

/// <summary>One station card: state, and what its single power button does.</summary>
public sealed class StationViewModel : ObservableObject
{
    /// <summary>How long the button waits for the station to react before it can be used again.</summary>
    public static readonly TimeSpan ReactionTimeout = TimeSpan.FromMinutes(3);

    private readonly BitmapSource? _picture;
    private readonly BitmapSource? _greyPicture;
    private ProbeResult _probe = new(NasState.Unknown);
    private bool _sending;
    private DateTime _waitUntil;

    public StationViewModel(NasStation station, Func<StationViewModel, Task> power, Action<StationViewModel> edit, Action<StationViewModel> remove)
    {
        Station = station;
        _picture = PictureStore.Load(station.Picture);
        _greyPicture = _picture is null ? null : PictureStore.ToGrey(_picture);
        PowerCommand = new RelayCommand(() => power(this), () => CanPower);
        EditCommand = new RelayCommand(() => edit(this), () => !_sending);
        RemoveCommand = new RelayCommand(() => remove(this), () => !_sending);
    }

    public NasStation Station { get; }
    public ICommand PowerCommand { get; }
    public ICommand EditCommand { get; }
    public ICommand RemoveCommand { get; }

    public string Name => Station.Name;
    public string Host => Station.Host;

    /// <summary>The user's picture, in colour only while the station is running; null = the NAS icon.</summary>
    public BitmapSource? Picture => IsOn ? _picture : _greyPicture;
    public bool HasFourBays => Station.IconBays == 4;
    public bool HasPicture => _picture is not null;

    public NasState State => _probe.State;
    public StationActivity Activity { get; private set; }

    public bool IsOn => State == NasState.Running && Activity == StationActivity.None;

    /// <summary>Usable only when it is clear what the button does: running = shut down, off = power on.</summary>
    public bool CanPower => Activity == StationActivity.None && State is (NasState.Running or NasState.Off);

    public StationLight Light => Activity != StationActivity.None ? StationLight.Changing : State switch
    {
        NasState.Running => StationLight.Running,
        NasState.Transitional => StationLight.Changing,
        NasState.Off => StationLight.Off,
        _ => StationLight.Unknown,
    };

    public string StateText => Activity switch
    {
        StationActivity.Waking => L.BusyWaking,
        StationActivity.ShuttingDown => L.BusyShuttingDown,
        _ => State switch
        {
            NasState.Running => L.StateRunning,
            NasState.Transitional => L.StateTransitional,
            NasState.Off => _probe.NameNotResolved ? $"{L.StateOff} ({L.NameNotResolved})" : L.StateOff,
            _ => L.StateUnknown,
        },
    };

    public string PowerText => !CanPower ? L.PowerWait : State == NasState.Running ? L.Shutdown : L.Wake;

    /// <summary>Name for screen readers, e.g. "Shut down: diskstation".</summary>
    public string PowerName => $"{PowerText}: {Name}";

    /// <summary>The command is being sent; the station cannot be edited meanwhile.</summary>
    public void BeginAction(StationActivity activity)
    {
        Activity = activity;
        _sending = true;
        UpdateAll();
    }

    /// <summary>The command was sent. The card keeps showing it until the station gets there or the time is up.</summary>
    public void ActionSent(DateTime now)
    {
        _sending = false;
        _waitUntil = now + ReactionTimeout;
        UpdateAll();
    }

    public void ActionFailed()
    {
        _sending = false;
        Activity = StationActivity.None;
        UpdateAll();
    }

    public void ApplyProbe(ProbeResult probe, DateTime now)
    {
        _probe = probe;
        var target = Activity == StationActivity.Waking ? NasState.Running : NasState.Off;
        if (Activity != StationActivity.None && !_sending && (State == target || now >= _waitUntil))
            Activity = StationActivity.None;
        UpdateAll();
    }

    /// <summary>Everything on the card depends on the state and on the language.</summary>
    public void UpdateAll()
    {
        OnPropertyChanged("");
        CommandManager.InvalidateRequerySuggested();
    }
}
