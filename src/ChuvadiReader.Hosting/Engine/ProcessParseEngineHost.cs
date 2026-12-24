using System.Diagnostics;
using System.Runtime.InteropServices;
using ChuvadiReader.Platform;

namespace ChuvadiReader.Hosting.Engine;

/// <summary>
/// D-202, engine step 1: the engine as a separate program beside the app (Windows and Linux; section 4). It is the same
/// .NET and library files as the app (framework-dependent), started with D-219's heap cap. On Windows each engine goes
/// into a job object: killed when the app goes, no error-reporting round when it crashes, and D-219's 1.5 GB hard cap
/// on the whole process. On Linux the engine ends itself when the app dies (PR_SET_PDEATHSIG, in the engine).
/// </summary>
public sealed partial class ProcessParseEngineHost : IParseEngineHost
{
    private readonly string _engine;

    /// <param name="engineFolder">Where the engine program is; the app's own folder by default.</param>
    public ProcessParseEngineHost(string? engineFolder = null)
    {
        var folder = engineFolder ?? AppContext.BaseDirectory;
        _engine = Path.Combine(folder, OperatingSystem.IsWindows() ? "ChuvadiReader.Engine.exe" : "ChuvadiReader.Engine");
    }

    /// <summary>The engine is beside the app, and CHVD_NO_ENGINE=1 doesn't ask to read in the app instead.</summary>
    public bool HasEngine => File.Exists(_engine) && !InAppByChoice;

    /// <summary>Arun's decision (22 Dec, option B): the app ships its engine and it isn't beside the app, so the Reader
    /// says once that a damaged file could close Chuvadi. Not when CHVD_NO_ENGINE=1 asks to read in the app (the test
    /// switch), and not on the portal, where the server's missing engine is the operator's to fix, not the reader's.</summary>
    public bool EngineMissing => !File.Exists(_engine) && !InAppByChoice && Profile != EngineProfile.Portal;

    private static bool InAppByChoice => System.Environment.GetEnvironmentVariable("CHVD_NO_ENGINE") == "1";

    /// <summary>W-13 (D-247 (a)): this host's engine limits and start time; the desktop's by default. The portal
    /// registers its host with <see cref="EngineProfile.Portal"/>.</summary>
    public EngineProfile Profile { get; init; } = EngineProfile.Desktop;

    /// <summary>D-249 (6), W-1: called with each engine's process right after it starts and before it is sent anything,
    /// so a host can place it (the portal moves it into its own memory group). If it throws, that engine is ended and
    /// its start fails, as any failed start does (the request that wanted it says why).</summary>
    public Action<Process>? AfterStart { get; init; }

    /// <summary>Extra environment for the engine (the crash proofs set CHVD_ENGINE_TESTS).</summary>
    public Dictionary<string, string> Environment { get; } = new(StringComparer.Ordinal);

    public Task<IEngineProcess> StartAsync(EngineStart start, CancellationToken ct = default)
    {
        var info = new ProcessStartInfo(_engine)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = Path.GetDirectoryName(_engine)!,
        };
        // The runtime reads its settings as hex without "0x".
        if (start.HeapLimitBytes > 0) info.Environment["DOTNET_GCHeapHardLimit"] = start.HeapLimitBytes.ToString("x");
        // E-1 (D-240): on Linux the engine sets its own hard cap (RLIMIT_DATA) from this; Windows uses a job object.
        if (start.HardLimitBytes > 0 && !OperatingSystem.IsWindows())
        {
            info.Environment["CHVD_ENGINE_HARD_LIMIT"] = start.HardLimitBytes.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        info.Environment["CHVD_ENGINE_PARENT"] = System.Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        foreach (var (k, v) in Environment) info.Environment[k] = v;

        var process = Process.Start(info) ?? throw new InvalidOperationException("The reader's engine didn't start.");
        if (OperatingSystem.IsWindows()) WindowsJob.Put(process, start.HardLimitBytes);
        if (AfterStart is { } placed)
        {
            try
            {
                placed(process);
            }
            catch
            {
                try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { /* already gone */ }
                process.Dispose();
                throw;
            }
        }

        return Task.FromResult<IEngineProcess>(new Running(process));
    }

    private sealed class Running(Process process) : IEngineProcess
    {
        public Stream Input { get; } = process.StandardInput.BaseStream;

        public Stream Output { get; } = process.StandardOutput.BaseStream;

        public TextReader Errors { get; } = process.StandardError;

        public Task Exited { get; } = process.WaitForExitAsync();

        public void Kill()
        {
            try
            {
                if (!process.HasExited) process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
                // Already gone.
            }
        }

        public void Dispose() => process.Dispose();
    }

    /// <summary>Windows: one job object for all of this app's engines (section 12).</summary>
    private static partial class WindowsJob
    {
        private const int JobObjectExtendedLimitInformation = 9;
        private const uint KILL_ON_JOB_CLOSE = 0x2000, DIE_ON_UNHANDLED_EXCEPTION = 0x400, PROCESS_MEMORY = 0x100;
        private static readonly object Gate = new();
        private static IntPtr _job;

        public static void Put(Process process, long hardLimitBytes)
        {
            lock (Gate)
            {
                if (_job == IntPtr.Zero)
                {
                    _job = CreateJobObjectW(IntPtr.Zero, null);
                    if (_job == IntPtr.Zero) return;
                    var limits = new ExtendedLimits
                    {
                        Basic = new BasicLimits { LimitFlags = KILL_ON_JOB_CLOSE | DIE_ON_UNHANDLED_EXCEPTION | (hardLimitBytes > 0 ? PROCESS_MEMORY : 0) },
                        ProcessMemoryLimit = (UIntPtr)(ulong)Math.Max(0, hardLimitBytes),
                    };
                    var size = Marshal.SizeOf<ExtendedLimits>();
                    var buffer = Marshal.AllocHGlobal(size);
                    try
                    {
                        Marshal.StructureToPtr(limits, buffer, false);
                        SetInformationJobObject(_job, JobObjectExtendedLimitInformation, buffer, (uint)size);
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(buffer);
                    }
                }

                AssignProcessToJobObject(_job, process.Handle);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BasicLimits
        {
            public long PerProcessUserTimeLimit;
            public long PerJobUserTimeLimit;
            public uint LimitFlags;
            public UIntPtr MinimumWorkingSetSize;
            public UIntPtr MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public UIntPtr Affinity;
            public uint PriorityClass;
            public uint SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct IoCounters
        {
            public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount, ReadTransferCount, WriteTransferCount, OtherTransferCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ExtendedLimits
        {
            public BasicLimits Basic;
            public IoCounters Io;
            public UIntPtr ProcessMemoryLimit;
            public UIntPtr JobMemoryLimit;
            public UIntPtr PeakProcessMemoryUsed;
            public UIntPtr PeakJobMemoryUsed;
        }

        [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
        private static partial IntPtr CreateJobObjectW(IntPtr attributes, string? name);

        [LibraryImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool SetInformationJobObject(IntPtr job, int infoClass, IntPtr info, uint length);

        [LibraryImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool AssignProcessToJobObject(IntPtr job, IntPtr process);
    }
}
