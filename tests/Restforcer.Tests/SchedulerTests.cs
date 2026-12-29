using Restforcer;

public class SchedulerTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 5, 9, 0, 0, TimeSpan.FromHours(5));

    private readonly State _state = new() { LastSeen = T0, LastActive = T0 };
    private Scheduler _scheduler;

    public SchedulerTests() => _scheduler = Restart();

    private Scheduler Restart(double sessionStart = -60) => _scheduler = new Scheduler(_state, At(sessionStart));

    private static DateTimeOffset At(double minutes) => T0.AddMinutes(minutes);

    /// <summary>Ticks every 10 seconds, as the app would, and returns the last status.</summary>
    private Status Run(double from, double to, bool active = true, bool call = false)
    {
        var lastInput = At(from);
        Status status = default;
        for (var now = At(from); now <= At(to); now = now.AddSeconds(10))
        {
            status = _scheduler.Tick(now, active ? now : lastInput, call);
            if (status.Quit) break;
        }
        return status;
    }

    [Fact]
    public void Blocks_after_work_and_releases_after_break()
    {
        Assert.False(Run(0, 49.5).Blocking);
        var status = Run(50, 59.5);
        Assert.True(status.Blocking);
        Assert.Equal(At(60), status.Until);
        status = Run(60, 60);
        Assert.False(status.Blocking);
        Assert.Equal(At(110), status.Until);
    }

    [Fact]
    public void First_launch_is_not_taken_for_a_finished_rest()
    {
        var status = new Scheduler(new State { QuitRequested = true }, At(-60)).Tick(At(0), At(0), false);
        Assert.False(status.Quit);
        Assert.Equal(At(50), status.Until);
    }

    [Fact]
    public void Short_pause_does_not_reset_work_but_a_break_long_one_does()
    {
        Run(0, 20);
        Assert.Equal(At(50), Run(20, 29, active: false).Until);
        Run(29, 30);
        Assert.Equal(At(90), Run(30, 40, active: false).Until);
    }

    [Theory]
    [InlineData(41, 51)] // nine minutes of rest are behind, one is left
    [InlineData(50, 60)]
    public void Rest_just_before_the_break_is_a_part_of_it(double left, double until)
    {
        Run(0, left);
        Assert.Equal(At(until), Run(left, 50, active: false).Until);
        Restart();
        // Moving the mouse during the break doesn't make it longer
        Assert.True(Run(50.2, until - 0.2).Blocking);
        Assert.False(Run(until, until).Blocking);
    }

    [Fact]
    public void Ten_minutes_of_rest_replace_the_break()
    {
        Run(0, 40);
        Assert.False(Run(40, 50, active: false).Blocking);
    }

    [Fact]
    public void Silent_call_is_not_rest()
    {
        Run(0, 20);
        Assert.Equal(At(50), Run(20, 45, active: false, call: true).Until);
        Assert.Equal(At(50), Run(45, 49, active: false).Until);
    }

    [Fact]
    public void Call_holds_the_break_and_a_full_one_follows()
    {
        Run(0, 40);
        var status = Run(40, 70, call: true);
        Assert.False(status.Blocking);
        Assert.True(status.InCall);
        status = Run(70.2, 71);
        Assert.True(status.Blocking);
        Assert.True(status.Until > At(80));
    }

    [Fact]
    public void Microphone_dropout_does_not_end_the_call()
    {
        Run(0, 55, call: true);
        Assert.False(_scheduler.Tick(At(55).AddSeconds(5), At(55), false).Blocking);
    }

    [Fact]
    public void Killing_the_app_does_not_escape_a_break()
    {
        Run(0, 51);
        Restart();
        Assert.True(Run(53, 53).Blocking);
        Assert.False(Run(60, 60).Blocking);
    }

    [Fact]
    public void Killing_the_app_does_not_count_as_rest()
    {
        Run(0, 30);
        Restart();
        Assert.True(Run(55, 55).Blocking);
    }

    [Fact]
    public void Rebooting_does_not_escape_a_break()
    {
        Run(0, 51);
        Restart(sessionStart: 53);
        Assert.True(Run(53.5, 53.5).Blocking);
    }

    [Fact]
    public void Quick_reboot_does_not_reset_work()
    {
        Run(0, 40);
        Restart(sessionStart: 42);
        Assert.Equal(At(50), Run(42.5, 42.5).Until);
    }

    [Fact]
    public void Shutdown_or_sleep_as_long_as_a_break_counts_as_rest()
    {
        Run(0, 40);
        Restart(sessionStart: 100);
        Assert.Equal(At(151), Run(101, 101).Until);

        // Asleep: the same process sees a gap, with fresh input that woke the computer
        Assert.Equal(At(250), Run(200, 200).Until);
    }

    [Theory]
    [InlineData(25, 5, 24, false)]
    [InlineData(25, 5, 25, true)]
    [InlineData(25, 5, 30, false)]
    [InlineData(25, 5, 55, true)]
    [InlineData(50, 10, 49, false)]
    [InlineData(50, 10, 50, true)]
    [InlineData(100, 20, 39, false)] // two-hour periods from midnight: 08:00 to 10:00, break at 09:40
    [InlineData(100, 20, 40, true)]
    [InlineData(100, 20, 60, false)]
    public void Clock_mode_follows_the_clock(int work, int rest, double minute, bool blocking)
    {
        _state.Active = Clock(work, rest);
        Assert.Equal(blocking, Run(minute, minute, active: false).Blocking);
    }

    [Fact]
    public void Clock_mode_blocks_only_the_rest_of_the_break_after_a_call()
    {
        _state.Active = Clock(50, 10);
        Assert.False(Run(45, 55, call: true).Blocking);
        var status = Run(55.2, 56);
        Assert.True(status.Blocking);
        Assert.Equal(At(60), status.Until);
    }

    [Fact]
    public void Settings_and_quit_wait_for_the_break_to_end()
    {
        Run(0, 49);
        _state.Pending = Clock(25, 5);
        _state.QuitRequested = true;
        Run(49, 59);
        Assert.Equal(Counting.Idle, _state.Active.Counting);
        Assert.True(Run(60, 60).Quit);
        Assert.Equal(Counting.Clock, _state.Active.Counting);
        Assert.False(_state.QuitRequested);
    }

    [Theory]
    [InlineData(55, true)] // killed or shut down in the middle of the break
    [InlineData(49, true)] // before it
    [InlineData(49, false)] // asleep
    public void Clock_mode_notices_a_break_that_ended_while_the_app_was_not_running(double lastSeen, bool restart)
    {
        _state.Active = Clock(50, 10);
        Run(45, lastSeen);
        _state.Pending = Clock(25, 5);
        _state.QuitRequested = true;
        if (restart) Restart();
        Assert.True(Run(61, 61).Quit);
        Assert.Equal(TimeSpan.FromMinutes(25), _state.Active.Work);

        // A request made after the break waits for the next one
        _state.QuitRequested = true;
        Assert.False(Run(62, 84).Quit);
        Assert.True(Run(85, 90).Quit);
    }

    [Theory]
    [InlineData("""{"Active":null}""")]
    [InlineData("""{"Active":{"CallApps":null,"CustomApps":null}}""")]
    [InlineData("""{"Active":{"CallApps":[null],"CustomApps":[null,{"Name":"x"}]}}""")]
    [InlineData("""{"Active":{"Counting":"Clock","Work":"00:00:00","Break":"00:00:00"}}""")]
    [InlineData("""{"Active":{"Counting":7,"Work":"10675199.02:48:05"}}""")]
    [InlineData("""{"Pending":{"CallApps":null,"Work":"-00:01:00"}}""")]
    public void Broken_values_are_repaired_and_the_rest_is_kept(string json)
    {
        var path = Path.GetTempFileName();
        File.WriteAllText(path, json.Insert(1, "\"Language\":\"de\","));
        var state = State.Load(path);
        File.Delete(path);
        Assert.Equal("de", state.Language);
        foreach (var settings in new[] { state.Active, state.Pending ?? state.Active })
        {
            state.Active = settings;
            Assert.Equal(TimeSpan.FromMinutes(50), settings.Work);
            Assert.True(Enum.IsDefined(settings.Counting));
            Assert.All(CallApps.Tiles(settings, app => app.Name), tile => Assert.All(tile.Processes, Assert.NotNull));
            new Scheduler(state, At(-60)).Tick(At(0), At(0), settings.CallApps.Any(_ => false));
        }
    }

    [Fact]
    public void State_survives_a_round_trip_and_a_broken_file()
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName(), "state.json");
        _state.BreakEnd = At(5);
        _state.Pending = Clock(25, 5);
        _state.Language = "ru";
        _state.Save(path);
        var loaded = State.Load(path);
        Assert.Equal(_state.BreakEnd, loaded.BreakEnd);
        Assert.Equal("ru", loaded.Language);
        Assert.Equal(_state.Pending.Work, loaded.Pending!.Work);
        Assert.Equal(Counting.Clock, loaded.Pending.Counting);

        File.WriteAllText(path, "{ broken");
        Assert.Equal(TimeSpan.FromMinutes(50), State.Load(path).Active.Work);
        Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
    }

    private static Settings Clock(int work, int rest) => new()
    {
        Work = TimeSpan.FromMinutes(work),
        Break = TimeSpan.FromMinutes(rest),
        Counting = Counting.Clock,
    };
}
