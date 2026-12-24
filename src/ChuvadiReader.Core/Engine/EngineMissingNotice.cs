using ChuvadiReader.Platform;

namespace ChuvadiReader.Core.Engine;

/// <summary>
/// Arun's decision (22 Dec, option B): when the host ships an engine and it is missing, Chuvadi carries on reading in
/// the app and says so once. The first document shown after start carries the bar; the other tabs don't, and hiding it
/// ends it for the rest of the run. One per app (registered with the app's state), so "once" holds across tabs.
/// </summary>
public sealed class EngineMissingNotice(IParseEngineHost host)
{
    public const string Text =
        "Chuvadi's protected reader is missing, so a damaged file could close Chuvadi. Reinstall to fix this.";

    private readonly object _gate = new();
    private string? _tabId;
    private bool _hidden;
    private bool? _missing;

    /// <summary>True when the bar belongs on <paramref name="tabId"/>: the engine is missing, the bar wasn't hidden,
    /// and this is the first tab that asked (it claims the bar).</summary>
    public bool ShowsOn(string tabId)
    {
        _missing ??= host.EngineMissing;
        if (_missing != true) return false;
        lock (_gate)
        {
            if (_hidden) return false;
            _tabId ??= tabId;
            return _tabId == tabId;
        }
    }

    /// <summary>The person hid the bar; it doesn't come back in this run.</summary>
    public void Hide()
    {
        lock (_gate) _hidden = true;
    }
}
