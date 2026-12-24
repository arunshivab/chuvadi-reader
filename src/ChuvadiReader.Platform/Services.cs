namespace ChuvadiReader.Platform;

// ─────────────────────────────────────────────────────────────────────────────
// File model (decision pending: option C "working path + write-back", see PLATFORM-INTERFACE.md §3).
//
// Core works on local file paths today, and the existing IFilePicker returns paths. Every host
// therefore guarantees that what it hands to Core is a readable local path:
//   * Windows / macOS / Linux: the real path.
//   * Android: a working copy in the app's private storage, made from the content URI.
//   * Web: a working copy in the signed-in person's encrypted, per-user server storage.
// After Core or Ui writes a file the person chose (Save, Save as, export to a folder), it calls
// IFileWriteBack.CommitAsync(path). Desktop hosts do nothing; Android writes the bytes back to
// the URI; Web stores the file and/or starts the browser download.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Outcome of <see cref="IFileWriteBack.CommitAsync"/>.</summary>
public enum WriteBackOutcome
{
    /// <summary>Nothing to do: the path is the real file (desktop hosts).</summary>
    NotNeeded,

    /// <summary>The bytes reached their destination.</summary>
    Done,

    /// <summary>The person cancelled (e.g. a browser download prompt).</summary>
    Cancelled,

    /// <summary>The destination refused the write. <see cref="WriteBackResult.Message"/> is user-facing.</summary>
    Failed,
}

/// <summary>Result of a write-back. <paramref name="Message"/> is short and user-facing.</summary>
public sealed record WriteBackResult(WriteBackOutcome Outcome, string? Message = null)
{
    public static readonly WriteBackResult NotNeeded = new(WriteBackOutcome.NotNeeded);

    public bool Succeeded => Outcome is WriteBackOutcome.NotNeeded or WriteBackOutcome.Done;
}

/// <summary>
/// Sends a file Chuvadi has just written at a local path back to where the person meant it to go.
/// Call it after every write to a path that came from a picker or from an opened document.
/// </summary>
public interface IFileWriteBack
{
    /// <summary>False on hosts where every path is the real file (desktop). Callers may skip the call.</summary>
    bool IsNeeded { get; }

    /// <summary>Commits one file, or every file inside a folder path returned by a folder picker.</summary>
    Task<WriteBackResult> CommitAsync(string localPath, CancellationToken ct = default);

    /// <summary>
    /// P-11: before a save writes into the file the person opened (<paramref name="localPath"/> is the path the tab
    /// works on), the host checks that the file behind it is still the one that was opened. On Android the tab works on
    /// a copy, so Core's SourceGuard can't see the person's document (AT-34). Throws Core's <c>SourceChangedException</c>
    /// with SourceGuard's sentence when it was replaced, moved or deleted, so nothing at all is written: not the person's
    /// file, and not the working copy either. Hosts whose paths are the real file have nothing to add.
    /// </summary>
    Task CheckSourceAsync(string localPath, CancellationToken ct = default) => Task.CompletedTask;
}

/// <summary>Host default for desktop: paths are real files.</summary>
public sealed class NoFileWriteBack : IFileWriteBack
{
    public bool IsNeeded => false;

    public Task<WriteBackResult> CommitAsync(string localPath, CancellationToken ct = default) =>
        Task.FromResult(WriteBackResult.NotNeeded);
}

/// <summary>
/// How a file or folder path is shown to the person: tooltips, accessible names (TalkBack reads them),
/// and the Library and watched-folder paths. Desktop paths are the real files, so they show as they
/// are; on Android every document is a working copy in the app's private cache, so the host shows
/// the document's own name and where it came from instead (AT-07).
/// </summary>
public interface IPathLabels
{
    /// <summary>The person-facing label for a path; empty for a null or empty path.</summary>
    string Describe(string? path);
}

/// <summary>Default: the path itself (Windows, macOS, Linux, Web).</summary>
public sealed class PlainPathLabels : IPathLabels
{
    public string Describe(string? path) => path ?? string.Empty;
}

/// <summary>
/// D-158: whose drawn page images these are. A page image is served only to its owner. In the app hosts there is one
/// person and one process, so the default is a constant. The portal registers its own (per connection): the
/// signed-in user and their session, the same value its page-image endpoint checks on every request.
/// </summary>
public interface IPageImageOwner
{
    /// <summary>The owner of images drawn now. Never null.</summary>
    string Current { get; }
}

/// <summary>Default for the app hosts (Windows, macOS, Linux, Android): one person per process.</summary>
public sealed class LocalPageImageOwner : IPageImageOwner
{
    public string Current => "local";
}

/// <summary>
/// D-202 (parse process, engine step 1): starts the engine, a separate process that does all the library work of
/// reading files, so a file that crashes or exhausts the reader takes down the engine and not the app. The host's only
/// job is to start the process and hand back its streams; the kit does the rest (the client, time limits, noticing a
/// death, restarts, holding back after repeated crashes, reopening documents).
/// </summary>
public interface IParseEngineHost
{
    /// <summary>False where the host has no engine yet (it then reads in the app, as before engine step 1).</summary>
    bool HasEngine { get; }

    /// <summary>Starts one engine process with <paramref name="start"/>'s limits.</summary>
    Task<IEngineProcess> StartAsync(EngineStart start, CancellationToken ct = default);

    /// <summary>W-13 (D-247 (a)): the limits this host's engines run under and when the viewing engine starts. The
    /// desktop's unless the host says otherwise (the portal: <see cref="EngineProfile.Portal"/>).</summary>
    EngineProfile Profile => EngineProfile.Desktop;

    /// <summary>Arun's decision (22 Dec, option B): true when this host ships an engine but it isn't there (a damaged or
    /// partial install), so files are read in the app and a damaged file could close it. The Reader then says so
    /// once. False by default: a host without an engine step (Android, Mac) reads in the app by design.</summary>
    bool EngineMissing => false;
}

/// <summary>When the viewing engine starts.</summary>
public enum EngineStartsWhen
{
    /// <summary>About a second after the first screen, never in its way (E1; the desktop apps).</summary>
    SoonAfterFirstScreen,

    /// <summary>With the first document (E2): a person who opens nothing holds no engine (the portal, where many people
    /// share one server; D-221 Android when it gets its step).</summary>
    FirstDocument,
}

/// <summary>W-13 (D-247 (a)): a host's engine limits and start time, registered with its <see cref="IParseEngineHost"/>.
/// A writing job's engine runs under the same limits, as "tool".</summary>
/// <param name="Limits">The viewing engine's limits.</param>
/// <param name="Starts">When the viewing engine starts.</param>
public sealed record EngineProfile(EngineStart Limits, EngineStartsWhen Starts)
{
    /// <summary>D-219: 1 GB heap under a 1.5 GB hard cap, started soon after the first screen.</summary>
    public static readonly EngineProfile Desktop = new(new EngineStart(HeapLimitBytes: 1L << 30, HardLimitBytes: 3L << 29), EngineStartsWhen.SoonAfterFirstScreen);

    /// <summary>W-13: 768 MB heap under a 1 GB cap, started with the first document. The portal also puts each engine
    /// in its own memory group (W-1); the hard cap here is the same number, enforced by the engine itself on Linux.</summary>
    public static readonly EngineProfile Portal = new(new EngineStart(HeapLimitBytes: 768L << 20, HardLimitBytes: 1L << 30), EngineStartsWhen.FirstDocument);
}

/// <summary>The limits an engine runs under (D-219: desktop 1 GB heap, 1.5 GB hard cap; D-221: Android lower).</summary>
/// <param name="HeapLimitBytes">The managed-heap cap the runtime enforces inside the engine.</param>
/// <param name="HardLimitBytes">The operating system's cap on the whole process, where the host has one (a Windows job
/// object); 0 for none.</param>
/// <param name="Purpose">"view" for the long-lived viewing engine; "tool" for a writing job's.</param>
public sealed record EngineStart(long HeapLimitBytes, long HardLimitBytes, string Purpose = "view");

/// <summary>One running engine process.</summary>
public interface IEngineProcess : IDisposable
{
    /// <summary>App → engine.</summary>
    Stream Input { get; }

    /// <summary>Engine → app.</summary>
    Stream Output { get; }

    /// <summary>The engine's error stream, which the kit watches: the runtime writes "Stack overflow" or "Fatal error"
    /// there before the process finishes dying (on Windows, seconds before).</summary>
    TextReader Errors { get; }

    /// <summary>Completes when the process has ended.</summary>
    Task Exited { get; }

    /// <summary>Ends the process now (a time limit passed, or it is known to be dying).</summary>
    void Kill();
}

/// <summary>
/// W-10 (D-247 (b)): where a host keeps the appearance settings (theme, interface size, motion, reading and Arrange
/// layout; the list is <c>ChuvadiReader.Core.Storage.AppearanceSettings.Keys</c>), when not with the rest of the app's
/// state. The portal keeps them only in the person's own browser, nothing on the server; the desktop apps keep them
/// with everything else (<see cref="NoAppearanceStorage"/>). Names, folders, recent files and paths never come here.
/// </summary>
/// <remarks>The kit can ask before the page's scripts are reachable (a settings page loaded first): answer null then
/// (the defaults show), never throw.</remarks>
public interface IAppearanceStorage
{
    /// <summary>True where this host keeps appearance settings here, apart from the app's state.</summary>
    bool KeepsAppearance { get; }

    Task<string?> GetAsync(string key, CancellationToken ct = default);

    Task SetAsync(string key, string value, CancellationToken ct = default);
}

/// <summary>Default: appearance settings stay with the rest of the app's state.</summary>
public sealed class NoAppearanceStorage : IAppearanceStorage
{
    public bool KeepsAppearance => false;

    public Task<string?> GetAsync(string key, CancellationToken ct = default) => Task.FromResult<string?>(null);

    public Task SetAsync(string key, string value, CancellationToken ct = default) => Task.CompletedTask;
}

/// <summary>Default: no engine; files are read in the app (hosts before their engine step).</summary>
public sealed class NoParseEngineHost : IParseEngineHost
{
    public bool HasEngine => false;

    public Task<IEngineProcess> StartAsync(EngineStart start, CancellationToken ct = default) =>
        throw new NotSupportedException("This host has no parse engine.");
}

/// <summary>
/// WT-34 / D-230: where Arrange's Open session… may take a session file's PDFs and pictures from. A session file is
/// something a person hands in, so on a host shared by many people (the portal) the paths inside it are never
/// trusted: each source is matched by its file name to a file the person has in this session, and the session file
/// written for download carries no paths. On a person's own device (Windows, macOS, Linux, Android) the paths are
/// their own files and are trusted, as before.
/// </summary>
public interface ISessionSources
{
    /// <summary>True: open what a session file names by its path. False: match by file name to <see cref="PersonsFiles"/>
    /// only, and write no paths into a session file.</summary>
    bool TrustsPaths { get; }

    /// <summary>When <see cref="TrustsPaths"/> is false: the full paths of the files the person has in this session
    /// (their uploads), newest first. Nothing else is ever opened from a session file.</summary>
    IReadOnlyList<string> PersonsFiles();
}

/// <summary>Default for the app hosts (Windows, macOS, Linux, Android): one person, their own files.</summary>
public sealed class OwnSessionSources : ISessionSources
{
    public bool TrustsPaths => true;

    public IReadOnlyList<string> PersonsFiles() => [];
}

/// <summary>Folders the app uses. Replaces direct use of Environment.SpecialFolder in Core and Ui.</summary>
public interface IAppPaths
{
    /// <summary>Settings, sessions, recovery drafts. Per user on Web.</summary>
    string AppDataFolder { get; }

    /// <summary>Scratch files (renders, intermediate PDFs). Per user on Web; cleared by the host.</summary>
    string WorkingFolder { get; }

    /// <summary>Suggested default save folder, or null when the host has no visible file system (Web).</summary>
    string? DefaultSaveFolder { get; }
}

/// <summary>Who is using the app. Desktop: the local account name, never signed in until Sangam is added.</summary>
public interface IAccount
{
    bool IsSignedIn { get; }

    /// <summary>Name for the user chip, e.g. "Arun S.".</summary>
    string DisplayName { get; }

    /// <summary>Sangam ID when signed in.</summary>
    string? Email { get; }

    /// <summary>Organisation unit shown after the Sangam ID ("arun@apulki · Records", design 12b), or null.
    /// Default null, so existing implementations need no change.</summary>
    string? Unit => null;

    event Action? Changed;

    /// <summary>Starts Sangam sign-in. Returns false where sign-in isn't available yet.</summary>
    Task<bool> SignInAsync(CancellationToken ct = default);

    Task SignOutAsync(CancellationToken ct = default);
}

/// <summary>Text and image clipboard. Supersedes IImageClipboard and the JS navigator.clipboard call.</summary>
public interface IClipboard
{
    bool CanCopyText { get; }

    bool CanCopyImage { get; }

    Task SetTextAsync(string text, CancellationToken ct = default);

    /// <summary>Copies a PNG image (raw bytes).</summary>
    Task SetImageAsync(byte[] pngBytes, CancellationToken ct = default);
}

/// <summary>
/// "Show in folder": opens the system file manager with the file selected (Explorer, Finder,
/// the Linux desktop's file manager). Not available on Android or Web.
/// </summary>
public interface IFileManager
{
    bool IsAvailable { get; }

    Task<bool> RevealAsync(string localPath, CancellationToken ct = default);
}

/// <summary>Default for hosts without a file manager (Android, Web).</summary>
public sealed class NoFileManager : IFileManager
{
    public bool IsAvailable => false;

    public Task<bool> RevealAsync(string localPath, CancellationToken ct = default) => Task.FromResult(false);
}

/// <summary>Share sheet (Android, macOS). No Ui calls this yet; adding a Share action is a design decision for Arun.</summary>
public interface IShare
{
    bool IsAvailable { get; }

    Task<bool> ShareFileAsync(string localPath, string title, CancellationToken ct = default);
}

/// <summary>App lifecycle events the host raises on its UI thread.</summary>
public interface IAppLifecycle
{
    /// <summary>The app is going to the background or the page is closing: flush drafts and sessions now.</summary>
    event Func<Task>? Suspending;

    event Action? Resumed;

    /// <summary>
    /// Android back button / gesture. Handlers return true when they consumed it (closed a sheet,
    /// a card or a drawer). When nobody does, the host performs its default (leave the app).
    /// </summary>
    event Func<bool>? BackRequested;

    /// <summary>
    /// D-234 (AT-40, with Android's P-12): the Back nothing on screen took (raised after <see cref="BackRequested"/>
    /// when no handler consumed it). The Ui goes Home (a Settings section to Settings) and returns true; on Home it
    /// returns false and the host leaves, asking first about unsaved work (<see cref="IUnsavedWork"/>). A host never
    /// walks the web view's history. Hosts without a Back gesture never raise it.
    /// </summary>
    event Func<bool>? HomeRequested { add { } remove { } }
}

/// <summary>
/// D-190, D-194: work that closing the app would lose (marks drawn on a PDF and not saved; desks arranged and
/// neither bound nor saved in a session). The kit fills this; a host
/// only reads it. Before its window closes (the close button, Alt F4, Cmd Q, the last Back on Android) a host
/// checks <see cref="HasUnsavedWork"/> and, when it is true, holds the close and awaits
/// <see cref="ConfirmCloseAsync"/>: the Ui shows each such file and asks Save / Save as / Discard / Cancel
/// (only Save as where <see cref="PlatformCapabilities.SaveInPlace"/> is false, as on the portal), after asking
/// about Arrange (Save session / Discard / Cancel). The portal calls the same before Sign out.
/// True: close now. False: the person chose Cancel, or the question is already on screen; stay open.
/// A close the host cannot hold (the computer shutting down, the app swiped away) cannot be asked about.
/// </summary>
public interface IUnsavedWork
{
    /// <summary>True when closing now would lose something. Cheap; safe to read from any thread.</summary>
    bool HasUnsavedWork { get; }

    /// <summary>Asks the person. Callable from any thread (the Ui moves to its own dispatcher); the task
    /// completes when the person has answered. Bring the window to the front first if it is not.</summary>
    Task<bool> ConfirmCloseAsync();

    /// <summary>D-194: raised when <see cref="HasUnsavedWork"/> changes, on whatever thread the change happened.
    /// For a host that must act before a close is under way: on Linux a sign-out or shutdown can only be held
    /// by a lock taken beforehand, so the host takes it when this turns true and gives it up when it turns
    /// false. Hosts that only ask at close time need not listen.</summary>
    event Action? Changed;
}

/// <summary>One command the Ui offers (the same list the Ctrl K command bar shows).</summary>
/// <param name="Id">Stable id, e.g. "doc.print".</param>
/// <param name="Label">User-facing label.</param>
/// <param name="Group">Section it belongs to (File, Tabs, Document, Read, Mark, Arrange, Protect, View…).</param>
/// <param name="Keys">Canonical shortcut text ("Ctrl P"), or null. Show it with <see cref="IKeyLabels.Format"/>.</param>
/// <param name="IsEnabled">False when the command can't run now.</param>
/// <param name="DisabledReason">Why it is disabled (tooltip text), or null.</param>
/// <param name="IsSeparator">A divider between groups of menu items (Document menu only).</param>
public sealed record AppCommandInfo(
    string Id,
    string Label,
    string Group,
    string? Keys,
    bool IsEnabled,
    string? DisabledReason = null,
    bool IsSeparator = false);

/// <summary>
/// The Ui's commands for a native menu (macOS menu bar). Filled host-side from the shell's own
/// command registry — the Ui needs no hook. Read <see cref="Commands"/> / <see cref="DocumentMenu"/>
/// after each <see cref="Changed"/> and rebuild the menu.
/// </summary>
public interface IAppCommands
{
    /// <summary>Every command the Ctrl K bar can run right now (global + the mounted page's).</summary>
    IReadOnlyList<AppCommandInfo> Commands { get; }

    /// <summary>The top bar's Document ▾ menu, in order, separators included.</summary>
    IReadOnlyList<AppCommandInfo> DocumentMenu { get; }

    /// <summary>Raised when either list, or any enabled state, may have changed.</summary>
    event Action? Changed;

    /// <summary>Runs a command by id. Returns false when the id is unknown or the command is disabled.
    /// Call it on the Blazor dispatcher (e.g. <c>BlazorWebView.Dispatcher</c>), like any Ui action.</summary>
    Task<bool> InvokeAsync(string id);
}

/// <summary>
/// One extra third-party notices text a host ships itself, shown as its own tab on the Licences page
/// (coordinator, 7 Nov 2026) — e.g. the .NET runtime notices a self-contained host bundles (Android,
/// Linux, macOS). Read only when that tab opens, never at startup.
/// </summary>
public interface IHostNotices
{
    /// <summary>Tab label, e.g. ".NET runtime". Null: the host adds nothing (no tab).</summary>
    string? Title { get; }

    /// <summary>The full text, exactly as shipped. Called when the tab opens.</summary>
    string ReadText();
}

/// <summary>Default: no extra notices (Windows, which uses the installed .NET; Web).</summary>
public sealed class NoHostNotices : IHostNotices
{
    public string? Title => null;

    public string ReadText() => string.Empty;
}

/// <summary>One file dropped on the portal window (D-89 A). <paramref name="OpenRead"/> streams it from the
/// browser; read it within <see cref="IDroppedFiles.ReceiveAsync"/> (it can't be reopened later).</summary>
public sealed record DroppedFile(string Name, long Size, Func<CancellationToken, Stream> OpenRead);

/// <summary>
/// Files dropped on the web portal's window (D-89 option A). The Ui catches the drop and hands the
/// files here; the Web host stores each as the session's working copy (as its upload does) and opens
/// it through the kit's <c>IncomingFiles</c> router (Bench shelf or one tab each). Other hosts keep the
/// default: their windows take drops natively.
/// </summary>
public interface IDroppedFiles
{
    /// <summary>False: the Ui doesn't catch drops (default; desktop and Android).</summary>
    bool IsAvailable { get; }

    /// <summary>Largest file the host accepts, in bytes.</summary>
    long MaxFileBytes { get; }

    /// <summary>Stores and opens <paramref name="files"/>. Returns one short, user-facing message per
    /// file that couldn't be taken (e.g. "report.xlsx is larger than 50 MB"); empty when all were.</summary>
    Task<IReadOnlyList<string>> ReceiveAsync(IReadOnlyList<DroppedFile> files, CancellationToken ct = default);
}

/// <summary>Default: no Ui drop catcher.</summary>
public sealed class NoDroppedFiles : IDroppedFiles
{
    public bool IsAvailable => false;

    public long MaxFileBytes => 0;

    public Task<IReadOnlyList<string>> ReceiveAsync(IReadOnlyList<DroppedFile> files, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<string>>([]);
}
