namespace Restforcer;

/// <param name="Blocking">The screen must be locked now.</param>
/// <param name="Until">End of the break when blocking, otherwise start of the next one; already past when a call holds a break off.</param>
/// <param name="InCall">A call is on, so breaks are held off.</param>
/// <param name="Quit">The break the user asked to quit after is over.</param>
public readonly record struct Status(bool Blocking, DateTimeOffset Until, bool InCall, bool Quit);

/// <summary>Decides when to break. Has no clock or OS access of its own, so it can be tested.</summary>
/// <param name="sessionStart">When the user signed in to Windows.</param>
public sealed class Scheduler(State state, DateTimeOffset sessionStart)
{
    /// <summary>Apps drop the microphone for a moment when switching devices; that isn't the end of the call.</summary>
    private static readonly TimeSpan CallGrace = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan SleepGap = TimeSpan.FromSeconds(30);

    private DateTimeOffset _lastCall;
    private bool _ticked;

    public Status Tick(DateTimeOffset now, DateTimeOffset lastInput, bool micInCall)
    {
        if (micInCall) _lastCall = now;
        var call = now - _lastCall < CallGrace;

        if (state.WorkStart is null)
        {
            // First launch, or the first one after quitting: nothing is known about the time before it
            state.WorkStart = state.LastActive = state.LastSeen = now;
        }

        // After a restart, only a new Windows session proves the computer was off: killing the app is not a rest
        var wasOff = _ticked ? now - state.LastSeen > SleepGap : sessionStart > state.LastSeen;
        // The input that woke the computer must not hide the rest that came before it
        if (!wasOff) state.LastActive = Max(state.LastActive, call ? now : lastInput);
        var away = now - state.LastActive;
        var lastSeen = state.LastSeen;
        state.LastSeen = now;
        _ticked = true;

        return state.Active.Counting == Counting.Clock ? TickClock(now, call, lastSeen) : TickIdle(now, call, away);
    }

    private Status TickIdle(DateTimeOffset now, bool call, TimeSpan away)
    {
        if (state.BreakEnd is { } end)
        {
            // WorkStart stays, so a full break starts once the call is over
            if (call) state.BreakEnd = null;
            else if (now < end) return new Status(true, end, false, false);
            else return Finish(now, call);
        }
        else if (!call && away >= state.Active.Break)
        {
            return Finish(now, call);
        }
        else if (!call && now - state.WorkStart >= state.Active.Work)
        {
            // The rest right before the break is a part of it. Negative when the clock was set back
            state.BreakEnd = now + state.Active.Break - (away > TimeSpan.Zero ? away : TimeSpan.Zero);
            return new Status(true, state.BreakEnd.Value, false, false);
        }
        return new Status(false, NextBreak(now), call, false);
    }

    private Status TickClock(DateTimeOffset now, bool call, DateTimeOffset lastSeen)
    {
        var (start, inWindow) = Period(now);
        // A new period means that a break is over, even if the app was closed or the computer was asleep
        if (start > lastSeen) return Finish(now, call);
        if (!inWindow) return new Status(false, NextBreak(now), call, false);
        return call
            ? new Status(false, start + state.Active.Work, true, false)
            : new Status(true, start + state.Active.Work + state.Active.Break, false, false);
    }

    private Status Finish(DateTimeOffset now, bool call)
    {
        state.BreakEnd = null;
        state.WorkStart = now;
        if (state.Pending is { } pending)
        {
            state.Active = pending;
            state.Pending = null;
        }
        if (!state.QuitRequested) return new Status(false, NextBreak(now), call, false);
        state.QuitRequested = false;
        state.WorkStart = null; // time while the app isn't running isn't work
        return new Status(false, now, call, true);
    }

    private DateTimeOffset NextBreak(DateTimeOffset now) => state.Active.Counting == Counting.Clock
        ? Period(now).Start + state.Active.Work
        : state.WorkStart!.Value + state.Active.Work;

    /// <summary>The work+break period <paramref name="now"/> falls in; periods are laid out from local midnight.</summary>
    private (DateTimeOffset Start, bool InBreak) Period(DateTimeOffset now)
    {
        var length = state.Active.Work + state.Active.Break;
        var position = TimeSpan.FromTicks(now.TimeOfDay.Ticks % length.Ticks);
        return (now - position, position >= state.Active.Work);
    }

    private static DateTimeOffset Max(DateTimeOffset a, DateTimeOffset b) => a > b ? a : b;
}
