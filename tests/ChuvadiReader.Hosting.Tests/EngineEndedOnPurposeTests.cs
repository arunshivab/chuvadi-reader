using ChuvadiReader.Core.Engine;
using ChuvadiReader.Core.Reader;
using ChuvadiReader.Hosting.Engine;
using ChuvadiReader.Platform;
using Xunit;
using Path = System.IO.Path;

namespace ChuvadiReader.Hosting.Tests;

/// <summary>D-263 (1), Web's reload finding: a page reload ends the old connection's scope, and with it that scope's
/// engine, sometimes while one of its requests is still in the engine. That engine was ended on purpose, so it is no
/// death: nothing is counted against the file (W-17 would refuse a good file after two), no Died event, no back-off,
/// and the request ends as cancelled, not as "This file stopped the reader".</summary>
[Collection("Engine")]
public class EngineEndedOnPurposeTests
{
    private static ProcessParseEngineHost Host()
    {
        var here = AppContext.BaseDirectory;
        var config = new DirectoryInfo(here).Parent!.Name;
        var root = Path.GetFullPath(Path.Combine(here, "..", "..", "..", "..", ".."));
        var host = new ProcessParseEngineHost(Path.Combine(root, "src", "ChuvadiReader.Engine", "bin", config, "net10.0"));
        Assert.True(host.HasEngine);
        host.Environment["CHVD_ENGINE_TESTS"] = "1";
        return host;
    }

    private static byte[] Spin(int ms) =>
        System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new TestRequest(ms), typeof(TestRequest), EngineJson.Default);

    private static async Task InEngine(EngineConnection engine, int before)
    {
        for (var i = 0; i < 500 && engine.Requests == before; i++) await Task.Delay(10);
        Assert.Equal(before + 1, engine.Requests);
        await Task.Delay(150);   // well inside the request
    }

    [Theory]
    [InlineData("view")]
    [InlineData("tool")]
    public async Task An_engine_ended_by_its_owner_mid_request_is_not_a_death(string purpose)
    {
        var ledger = new EngineLedger();
        var deaths = 0;
        ledger.Died += _ => Interlocked.Increment(ref deaths);
        var host = Host();
        var path = Path.Combine(Path.GetTempPath(), $"large-format-{Guid.NewGuid():N}.pdf");
        var engine = new EngineConnection(host, host.Profile.Limits with { Purpose = purpose }, ledger);
        await engine.SendAsync(EngineWire.Ping, [], TimeSpan.FromSeconds(30), null);   // started

        var before = engine.Requests;
        var reading = engine.SendAsync(EngineWire.TestSpin, Spin(20_000), TimeSpan.FromSeconds(60), "large-format.pdf", path: path);
        await InEngine(engine, before);
        engine.Dispose();   // the reload: the old scope goes, its engine with it

        var ex = await Assert.ThrowsAnyAsync<Exception>(() => reading);
        Assert.IsNotType<EngineStoppedException>(ex);
        Assert.True(ex is OperationCanceledException or ObjectDisposedException, ex.GetType().Name);
        Assert.Equal(0, ledger.StopsOf(path));
        Assert.False(ledger.IsRefused(path));
        Assert.Equal(0, Volatile.Read(ref deaths));
        Assert.Equal(0, engine.Stops);
    }

    [Fact]
    public async Task Twice_ended_on_purpose_the_file_still_opens()
    {
        var ledger = new EngineLedger();
        var host = Host();
        var path = Path.Combine(Path.GetTempPath(), $"large-format-{Guid.NewGuid():N}.pdf");
        File.WriteAllBytes(path, [.. "%PDF-1.4 a good file"u8]);   // a fingerprint, so a second death would refuse it
        for (var i = 0; i < 2; i++)
        {
            var engine = new EngineConnection(host, host.Profile.Limits, ledger);
            await engine.SendAsync(EngineWire.Ping, [], TimeSpan.FromSeconds(30), null);
            var before = engine.Requests;
            var reading = engine.SendAsync(EngineWire.TestSpin, Spin(20_000), TimeSpan.FromSeconds(60), "large-format.pdf", path: path);
            await InEngine(engine, before);
            engine.Dispose();
            await Assert.ThrowsAnyAsync<Exception>(() => reading);
        }

        using var next = new EngineConnection(host, host.Profile.Limits, ledger);
        Assert.False(ledger.IsRefused(path));
        await next.SendAsync(EngineWire.Ping, [], TimeSpan.FromSeconds(30), "large-format.pdf", path: path);   // not refused
    }

    [Fact]
    public async Task Real_crashes_are_still_deaths_and_two_refuse_the_file()
    {
        var ledger = new EngineLedger();
        var host = Host();
        var path = Path.Combine(Path.GetTempPath(), $"crash-{Guid.NewGuid():N}.pdf");
        File.WriteAllBytes(path, [.. "%PDF-1.4 a bad file"u8]);
        using var engine = new EngineConnection(host, host.Profile.Limits, ledger);
        for (var i = 1; i <= 2; i++)
        {
            await Assert.ThrowsAsync<EngineStoppedException>(() =>
                engine.SendAsync(EngineWire.TestCrash, Spin(0), TimeSpan.FromSeconds(30), "crash.pdf", path: path));
            Assert.Equal(i, ledger.StopsOf(path));
        }

        for (var i = 0; i < 100 && !ledger.IsRefused(path); i++) await Task.Delay(20);   // the refusal is written off the request's thread
        Assert.True(ledger.IsRefused(path));
        Assert.Equal(2, engine.Stops);
    }
}
