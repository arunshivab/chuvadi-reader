using ChuvadiReader.Core.Engine;
using ChuvadiReader.Hosting.Engine;
using ChuvadiReader.Platform;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Path = System.IO.Path;

namespace ChuvadiReader.Hosting.Tests;

/// <summary>Arun's decision (22 Dec, option B): when the engine is missing on Windows or Linux, Chuvadi reads in the
/// app and says so once ("Chuvadi's protected reader is missing…"). Not for hosts without an engine step, not for the
/// portal, and not when CHVD_NO_ENGINE=1 asks to read in the app.</summary>
public class EngineMissingNoticeTests
{
    private sealed class Host(bool missing) : IParseEngineHost
    {
        public bool HasEngine => !missing;

        public bool EngineMissing => missing;

        public Task<IEngineProcess> StartAsync(EngineStart start, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private static string EmptyFolder()
    {
        var dir = Path.Combine(Path.GetTempPath(), "chvd-no-engine-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    [Fact]
    public void A_desktop_host_with_no_engine_beside_it_says_the_engine_is_missing()
    {
        var host = new ProcessParseEngineHost(EmptyFolder());
        Assert.False(host.HasEngine);
        Assert.True(host.EngineMissing);
    }

    [Fact]
    public void The_portal_never_says_so_to_the_reader()
    {
        var host = new ProcessParseEngineHost(EmptyFolder()) { Profile = EngineProfile.Portal };
        Assert.False(host.EngineMissing);
    }

    [Fact]
    public void A_host_without_an_engine_step_reads_in_the_app_without_a_bar()
    {
        IParseEngineHost host = new NoParseEngineHost();
        Assert.False(host.EngineMissing);
        Assert.False(new EngineMissingNotice(host).ShowsOn("t1"));
    }

    [Fact]
    public void The_bar_shows_on_the_first_document_only()
    {
        var notice = new EngineMissingNotice(new Host(missing: true));
        Assert.True(notice.ShowsOn("t1"));
        Assert.False(notice.ShowsOn("t2"));
        Assert.True(notice.ShowsOn("t1"));   // the same tab keeps it on each render
    }

    [Fact]
    public void Hidden_it_stays_hidden_for_the_run()
    {
        var notice = new EngineMissingNotice(new Host(missing: true));
        Assert.True(notice.ShowsOn("t1"));
        notice.Hide();
        Assert.False(notice.ShowsOn("t1"));
        Assert.False(notice.ShowsOn("t2"));
    }

    [Fact]
    public void No_bar_when_the_engine_is_there()
    {
        Assert.False(new EngineMissingNotice(new Host(missing: false)).ShowsOn("t1"));
    }

    [Fact]
    public void One_notice_per_app_from_the_kit()
    {
        var services = new ServiceCollection();
        services.AddChuvadiReader(AppStateLifetime.Process);
        using var sp = services.BuildServiceProvider();
        var a = sp.GetRequiredService<EngineMissingNotice>();
        var b = sp.GetRequiredService<EngineMissingNotice>();
        Assert.Same(a, b);
        Assert.False(a.ShowsOn("t1"));   // the kit's default host has no engine step
    }
}
