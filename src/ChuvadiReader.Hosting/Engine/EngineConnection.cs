using ChuvadiReader.Core.Engine;
using ChuvadiReader.Platform;

namespace ChuvadiReader.Hosting.Engine;

/// <summary>
/// D-202, engine step 1: the app's side of one engine process. One request at a time, in order. The app keeps the
/// clock: a request past its limit ends the engine ("it took too long"). The engine's stderr is watched: the moment
/// the runtime writes that it is dying (a stack overflow, a fatal error), the engine is ended and the request fails at
/// once, without waiting for the process to finish dying (on Windows that took 5–7 s, section 12). The next request
/// starts a new engine; the sessions open their files again on it.
/// </summary>
public sealed class EngineConnection : IDisposable
{
    private static readonly string[] DyingLines = ["Stack overflow", "Fatal error", "Process terminated", "OutOfMemory", "Out of memory"];
    private readonly IParseEngineHost _host;
    private readonly EngineStart _limits;
    private readonly SemaphoreSlim _gate = new(1, 1);

    // Linux 36b: a Cancel is written beside a request waiting for its answer, so every write to the engine takes this.
    private readonly object _writing = new();
    private readonly EngineLedger _ledger;
    private IEngineProcess? _process;
    private TaskCompletionSource<string>? _dying;
    private int _generation;
    private volatile bool _disposed;   // D-263: read by a request whose engine its owner ended, so that end is no death

    /// <param name="host">Starts the engine processes.</param>
    /// <param name="limits">The limits each engine runs under, and its purpose.</param>
    /// <param name="ledger">The process's record of engine deaths (portal contract items 1 and 2), shared by every
    /// engine; a ledger of this connection's own when none is given (tests).</param>
    public EngineConnection(IParseEngineHost host, EngineStart limits, EngineLedger? ledger = null)
    {
        _host = host;
        _limits = limits;
        _ledger = ledger ?? new EngineLedger();
    }

    /// <summary>The record of engine deaths this connection reports to.</summary>
    public EngineLedger Ledger => _ledger;

    /// <summary>Counts engine starts; a session opened on an earlier one opens its file again.</summary>
    public int Generation => _generation;

    public bool IsRunning => _process is { Exited.IsCompleted: false };

    /// <summary>How many requests were sent to an engine (CR21's proof reads it).</summary>
    public int Requests { get; private set; }

    /// <summary>How many engines have stopped while a request was running (the crash proofs read it).</summary>
    public int Stops { get; private set; }

    /// <summary>What the runtime last said as an engine died (kept for the bar's detail and the logs).</summary>
    public string? LastDyingLine { get; private set; }

    /// <summary>E1 (D-202): the engine starts about a second after the first screen, in the background.</summary>
    public void WarmUpSoon() => StartInBackground(TimeSpan.FromSeconds(1));

    /// <summary>Starts an engine in the background after <paramref name="delay"/>, unless one is running. After a death
    /// the replacement starts at once (Windows proof, 2 Dec: a fresh engine takes about 1.3 s even ReadyToRun, which
    /// came off the person's wait for the next file). The back-off rest still applies.</summary>
    private void StartInBackground(TimeSpan delay) => _ = Task.Run(async () =>
    {
        if (delay > TimeSpan.Zero) await Task.Delay(delay).ConfigureAwait(false);
        await _gate.WaitAsync().ConfigureAwait(false);
        if (_disposed)
        {
            _gate.Release();
            return;
        }

        try
        {
            await EnsureStartedAsync(CancellationToken.None).ConfigureAwait(false);
            if (_disposed) EndProcess();   // the app closed while it started
        }
        catch { /* the first request starts it, and says what's wrong */ }
        finally { _gate.Release(); }
    });

    /// <summary>Sends one request and returns the answer's payload.</summary>
    /// <exception cref="EngineStoppedException">The engine stopped while it was running: too long, too much memory, or a crash.</exception>
    /// <param name="op">The request (<see cref="EngineWire"/>).</param>
    /// <param name="payload">Its body.</param>
    /// <param name="limit">How long it may take before the engine is ended ("it took too long").</param>
    /// <param name="fileName">The file's name, for the bar.</param>
    /// <param name="ct">Stops waiting for a turn; a request already sent is answered and its answer dropped.</param>
    /// <param name="path">The file the request reads, so a file that stops the engine is known (no loops).</param>
    /// <param name="print">W-17 (D-260): for a request that carries its file's bytes rather than a path (a writing job),
    /// their SHA-256 (<see cref="EngineLedger.Fingerprint(ReadOnlySpan{byte})"/>), worked out only when needed: before
    /// the request when something is refused, and after a death. Ignored when <paramref name="path"/> is given.</param>
    public async Task<byte[]> SendAsync(byte op, byte[] payload, TimeSpan limit, string? fileName, CancellationToken ct = default, string? path = null,
        Func<string>? print = null)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ct.ThrowIfCancellationRequested();   // CR21: its tab closed while it waited for its turn
            // Portal contract item 2: a file refused for this person (stopped engines twice, here or in a worker before
            // this one) never reaches an engine; it says what a second stop says.
            if (path is not null && _ledger.IsRefused(path)) throw new EngineStoppedException("stopped", fileName, Math.Max(2, _ledger.StopsOf(path)));
            string? printed = null;
            if (path is null && print is not null && _ledger.AnyRefused && _ledger.IsRefusedPrint(printed = print()))
                throw new EngineStoppedException("stopped", fileName, Math.Max(2, _ledger.StopsOfPrint(printed)));
            var process = await EnsureStartedAsync(ct).ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            Requests++;
            var dying = _dying!.Task;
            var exchange = Task.Run(() =>
            {
                lock (_writing) EngineWire.Write(process.Input, op, payload);
                return EngineWire.Read(process.Output, _limits.Purpose == "view" ? EngineWire.MaxFrame : EngineWire.MaxJobFrame);
            }, CancellationToken.None);

            var first = await Task.WhenAny(exchange, dying, Task.Delay(limit, CancellationToken.None)).ConfigureAwait(false);
            // B-46 (D-247 A): an exchange that failed (the engine died while the request was still being written, so
            // "Broken pipe") is an engine stop like any other, with the usual message and back-off, never the raw error.
            _ = exchange.ContinueWith(static t => _ = t.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
            if (first == exchange && exchange.IsCompletedSuccessfully && exchange.Result is { } answer)
            {
                if (answer.Code == EngineWire.Ok) return answer.Payload;
                throw ToException(EngineWire.Read<ErrorReply>(answer.Payload), fileName, _limits.Purpose == "view");
            }

            // D-263 (1), Web's reload finding: the owner ended this engine (its scope went: a page reload on the portal, the
            // app closing) while this request was in it. That is no death: nothing is counted against the file (W-17
            // would refuse a good file after two), no Died event, no back-off, no replacement. The request is cancelled.
            if (_disposed) throw new OperationCanceledException("The engine was closed with its owner while this request was in it.");

            // Past its time, dying, or gone: end it now; the next request starts another.
            // Android's P-14 (run 113): the reason comes from this engine's own last words (its dying line, or "exited"),
            // never the engine before's: kept across engines, a stop for memory made every later crash read "memory".
            var said = dying.IsCompletedSuccessfully ? dying.Result : null;
            var reason = first == exchange || first == dying
                ? (said is not null && said.Contains("memory", StringComparison.OrdinalIgnoreCase) ? "memory" : "stopped")
                : "time";
            Stops++;
            EndProcess();
            if (path is null && print is not null) printed ??= print();   // W-17: the job's bytes, counted and refused like a file
            var times = _ledger.NoteDeath(reason, _limits.Purpose, fileName, path, path is null ? printed : null);   // portal contract item 1: the event follows

            StartInBackground(TimeSpan.Zero);   // the replacement, ready for the next file (it waits for this turn to end)
            throw new EngineStoppedException(reason, fileName, times);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Linux 36b: stops document <paramref name="id"/>'s render if the engine is drawing it now. Written at
    /// once, beside the request waiting for its answer (the engine reads it on its own thread and never answers it), so
    /// a closed tab's heavy page doesn't hold up the next file. Nothing happens when the engine isn't running.</summary>
    public void Cancel(int id)
    {
        if (!IsRunning || _process is not { } process) return;
        try
        {
            var payload = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new IdRequest(id), EngineJson.Default.IdRequest);
            lock (_writing) EngineWire.Write(process.Input, EngineWire.Cancel, payload);
        }
        catch (Exception) { /* the engine is going: nothing to stop */ }
    }

    /// <summary>A request whose answer nobody waits for (focus, drop cache, close). Never starts an engine.</summary>
    public void Post(byte op, byte[] payload)
    {
        if (!IsRunning) return;
        _ = Task.Run(async () =>
        {
            try { await SendAsync(op, payload, EngineLimits.Small, null).ConfigureAwait(false); }
            catch { /* best effort */ }
        });
    }

    /// <summary>How many times <paramref name="path"/> has stopped the engine in this run.</summary>
    public int StopsOf(string path)
    {
        return _ledger.StopsOf(path);
    }

    /// <summary>D-202 section 6: after 3 engine deaths in a minute, the next start waits 5 s, then 20 s, then 60 s, so
    /// a hostile file can't keep a processor busy restarting. Zero when there's no wait.</summary>
    public TimeSpan RestBeforeStart() => _ledger.RestBeforeStart();

    /// <summary>When the engine is resting before its next start (the tabs waiting can say so); null when not.</summary>
    public DateTime? RestingUntil { get; private set; }

    /// <summary>For tests: how long the rests are.</summary>
    public double RestScale { get; set; } = 1;

    private async Task<IEngineProcess> EnsureStartedAsync(CancellationToken ct)
    {
        if (_process is { Exited.IsCompleted: false } running) return running;
        EndProcess();
        var rest = RestBeforeStart();
        if (rest > TimeSpan.Zero)
        {
            rest *= RestScale;
            RestingUntil = DateTime.UtcNow + rest;
            try { await Task.Delay(rest, ct).ConfigureAwait(false); }
            finally { RestingUntil = null; }
            _ledger.Rested();
        }

        var process = await _host.StartAsync(_limits, ct).ConfigureAwait(false);
        var dying = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var watching = Task.Run(() => WatchErrors(process, dying));
        // Linux finding 3: the exit can be seen before the engine's last error line is read ("Stack overflow", "Out of
        // memory"), and the reason would be decided without it. On exit, let the error stream finish first (it ends
        // with the process; at most a second).
        _ = process.Exited.ContinueWith(async _ =>
        {
            await Task.WhenAny(watching, Task.Delay(TimeSpan.FromSeconds(1))).ConfigureAwait(false);
            dying.TrySetResult("exited");
        }, TaskScheduler.Default).Unwrap();
        _process = process;
        _dying = dying;
        Interlocked.Increment(ref _generation);
        return process;
    }

    private void WatchErrors(IEngineProcess process, TaskCompletionSource<string> dying)
    {
        try
        {
            while (process.Errors.ReadLine() is { } line)
            {
                if (DyingLines.Any(d => line.Contains(d, StringComparison.OrdinalIgnoreCase)))
                {
                    LastDyingLine = line.Trim();
                    // Its words are recorded before it is ended: ending it closes its pipe, and the request may see that
                    // first, so the reason must already be there to read (P-14, piece 6).
                    dying.TrySetResult(line);
                    process.Kill();   // don't wait for it to finish dying
                    return;
                }
            }
        }
        catch
        {
            // The stream closed with the process.
        }
    }

    private void EndProcess()
    {
        // Taken once: the time-out path and Dispose can both get here.
        if (Interlocked.Exchange(ref _process, null) is not { } process) return;
        try { process.Kill(); } catch { }
        process.Dispose();
    }

    /// <param name="e">The engine's description of the failure.</param>
    /// <param name="fileName">The file it was working on.</param>
    /// <param name="viewing">The viewing engine. A writing job's engine answers with the exceptions the tool throws in the
    /// app, so the Ui tells them as before: the library's own password exception, and a general failure that is not an
    /// <see cref="InvalidOperationException"/> stays one that isn't.</param>
    private static Exception ToException(ErrorReply e, string? fileName, bool viewing) => e.Kind switch
    {
        "password" when !viewing => new Chuvadi.Pdf.Primitives.PdfPasswordRequiredException(e.Supplied),
        "failed" when !viewing => new Exception(e.Message),
        "invalid" => new InvalidOperationException(e.Message),
        "cancelled" => new OperationCanceledException(e.Message),
        "password" => new PasswordNeededException(e.Supplied),
        "damaged" => new Chuvadi.Pdf.Primitives.PdfCorruptionException(e.Message),
        "notfound" => new FileNotFoundException(e.Message, fileName),
        "io" => new IOException(e.Message),
        "memory" => new EngineStoppedException("memory", fileName),
        "lock" => new ChuvadiReader.Core.Documents.LockNeedsPasswordException(
            Enum.TryParse<ChuvadiReader.Core.Documents.LockNeed>(e.Reason, out var need) ? need : ChuvadiReader.Core.Documents.LockNeed.OwnerPassword, e.Message),
        "assemble" => new ChuvadiReader.Core.Documents.AssembleNeedsOwnerException(e.Reason ?? fileName ?? string.Empty),
        "textnotheld" => new ChuvadiReader.Core.Documents.TextNotHeldException(e.Message),
        "passwordremoval" => new ChuvadiReader.Core.Documents.PasswordRemovalRefusedException(e.Message),
        "lockchoice" => new InvalidOperationException(e.Message),
        "sourcechanged" => new ChuvadiReader.Core.Reader.SourceChangedException(e.Reason == "missing", e.Message),
        "view" => new ChuvadiReader.Core.Documents.DocumentViewException(
            Enum.TryParse<ChuvadiReader.Core.Documents.ViewErrorReason>(e.Reason, out var why) ? why : ChuvadiReader.Core.Documents.ViewErrorReason.Other, e.Message,
            e.Detail is null ? null : new Exception(e.Detail)),   // WT-10: the system's own text, shown under Details
        _ => new InvalidOperationException(e.Message),
    };

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (Volatile.Read(ref _process) is { } p)
        {
            try { lock (_writing) EngineWire.Write(p.Input, EngineWire.Quit, []); } catch { }
        }

        EndProcess();
    }
}
