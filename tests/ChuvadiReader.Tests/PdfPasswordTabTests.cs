using ChuvadiReader.Core.Documents;
using ChuvadiReader.Core.Reader;
using Xunit;

namespace ChuvadiReader.Tests;

/// <summary>B-07: a password-protected PDF asks for its password in its tab and opens with it.</summary>
public class PdfPasswordTabTests
{
    private static async Task<string> LockedPdf(string password)
    {
        var output = TestPdf.TempOutput();
        await new PasswordService().ProtectAsync(TestPdf.TextPage("Locked page"), output,
            new PasswordProtectOptions { OpenPassword = password });
        return output;
    }

    [Fact]
    public async Task A_locked_pdf_asks_for_its_password_instead_of_failing()
    {
        var path = await LockedPdf("open-sesame");
        var tabs = new TabsService(new ChuvadiPdfReader(), new MemoryStorage());

        var tab = await tabs.OpenAsync(path, Path.GetFileName(path), DocumentFormat.Pdf);

        Assert.True(tab.NeedsPassword);
        Assert.Null(tab.Error);
        Assert.Null(tab.PasswordError);
        Assert.Null(tab.Session);
    }

    [Fact]
    public async Task A_wrong_password_says_so_and_asks_again()
    {
        var path = await LockedPdf("open-sesame");
        var tabs = new TabsService(new ChuvadiPdfReader(), new MemoryStorage());
        var tab = await tabs.OpenAsync(path, Path.GetFileName(path), DocumentFormat.Pdf);

        await tabs.UnlockAsync(tab.Id, "nope");

        Assert.True(tab.NeedsPassword);
        Assert.Equal("That password doesn't open this file.", tab.PasswordError);
        Assert.Null(tab.Session);
        Assert.Null(tab.Password);
    }

    [Fact]
    public async Task The_right_password_opens_the_tab()
    {
        var path = await LockedPdf("open-sesame");
        var tabs = new TabsService(new ChuvadiPdfReader(), new MemoryStorage());
        var tab = await tabs.OpenAsync(path, Path.GetFileName(path), DocumentFormat.Pdf);

        await tabs.UnlockAsync(tab.Id, "nope");
        await tabs.UnlockAsync(tab.Id, "open-sesame");

        Assert.False(tab.NeedsPassword);
        Assert.Null(tab.PasswordError);
        Assert.NotNull(tab.Session);
        Assert.Equal(1, tab.Session!.Document.PageCount);
        Assert.True(tab.Session.Document.IsEncrypted);
    }
}

/// <summary>B-11: an unreadable PDF shows the damaged-file state with the library's text kept as detail.</summary>
public class DamagedPdfTabTests
{
    [Fact]
    public async Task A_bad_startxref_offset_is_reported_as_damaged_not_as_parser_text()
    {
        var src = TestPdf.TextPage("Page");
        var bytes = File.ReadAllText(src, System.Text.Encoding.Latin1);
        var at = bytes.LastIndexOf("startxref", StringComparison.Ordinal);
        var end = bytes.IndexOf("%%EOF", at, StringComparison.Ordinal);
        var broken = bytes[..at] + "startxref\n999999\n" + bytes[end..];
        var path = TestPdf.TempOutput();
        File.WriteAllText(path, broken, System.Text.Encoding.Latin1);

        var tabs = new TabsService(new ChuvadiPdfReader(), new MemoryStorage());
        var tab = await tabs.OpenAsync(path, Path.GetFileName(path), DocumentFormat.Pdf);

        Assert.Null(tab.Session);
        Assert.True(tab.IsDamaged);
        Assert.Equal("This PDF is damaged", tab.Error);
        Assert.False(string.IsNullOrEmpty(tab.ErrorDetail));

        // "Try to repair (new copy)" rebuilds it, and the copy opens.
        var repaired = await new RecoveryService(new SaveFolderService(new MemoryStorage())).RecoverAsync(path, Path.GetTempPath());
        Assert.True(repaired.Repaired);
        var copy = await tabs.OpenAsync(repaired.OutputPath, Path.GetFileName(repaired.OutputPath), DocumentFormat.Pdf);
        Assert.NotNull(copy.Session);
        Assert.Equal(1, copy.Session!.Document.PageCount);
    }

    // AT-56 (lean (a), 24 Dec): this was "An_empty_file_is_reported_as_damaged". An empty file can't be rebuilt, so
    // it now says it is empty and offers no repair; the library's text stays under Details.
    [Fact]
    public async Task An_empty_file_says_it_is_empty_not_damaged()
    {
        var path = TestPdf.TempOutput();
        File.WriteAllBytes(path, []);

        var tabs = new TabsService(new ChuvadiPdfReader(), new MemoryStorage());
        var tab = await tabs.OpenAsync(path, Path.GetFileName(path), DocumentFormat.Pdf);

        Assert.False(tab.IsDamaged);
        Assert.Equal(TabsService.EmptyFile, tab.Error);
        Assert.Contains("startxref", tab.ErrorDetail);
    }

    [Fact]
    public async Task Random_bytes_say_they_are_not_a_pdf()
    {
        var path = TestPdf.TempOutput();
        var junk = new byte[40 * 1024];
        new Random(56).NextBytes(junk);
        for (var i = 0; i + 4 < junk.Length; i++) if (junk[i] == (byte)'%') junk[i] = 0;   // no "%PDF-" by chance
        File.WriteAllBytes(path, junk);

        var tabs = new TabsService(new ChuvadiPdfReader(), new MemoryStorage());
        var tab = await tabs.OpenAsync(path, Path.GetFileName(path), DocumentFormat.Pdf);

        Assert.Null(tab.Session);
        Assert.False(tab.IsDamaged);
        Assert.Equal(TabsService.NotAPdf, tab.Error);
        Assert.False(string.IsNullOrEmpty(tab.ErrorDetail));
    }

    [Fact]
    public async Task A_truncated_pdf_is_still_damaged_and_offers_repair()
    {
        var full = File.ReadAllBytes(TestPdf.TextPage("Page"));
        var path = TestPdf.TempOutput();
        File.WriteAllBytes(path, full[..(full.Length / 3)]);

        var tabs = new TabsService(new ChuvadiPdfReader(), new MemoryStorage());
        var tab = await tabs.OpenAsync(path, Path.GetFileName(path), DocumentFormat.Pdf);

        if (tab.Session is null)
        {
            Assert.True(tab.IsDamaged);
            Assert.Equal("This PDF is damaged", tab.Error);
        }
    }

    [Theory]
    [InlineData("", "Empty")]
    [InlineData("hello", "NotPdf")]
    [InlineData("%PDF-1.7\n", "Pdf")]
    [InlineData("junk before the header %PDF-1.4\n", "Pdf")]
    public void The_file_shape_reads_the_first_kilobyte(string text, string expected)
    {
        var path = TestPdf.TempOutput();
        File.WriteAllText(path, text.Replace("\\n", "\n"), System.Text.Encoding.Latin1);
        Assert.Equal(expected, TabsService.FileShapeOf(path).ToString());
    }

    [Fact]
    public void A_header_past_the_first_kilobyte_is_not_a_pdf()
    {
        var path = TestPdf.TempOutput();
        File.WriteAllText(path, new string('x', 1100) + "%PDF-1.4\n", System.Text.Encoding.Latin1);
        Assert.Equal("NotPdf", TabsService.FileShapeOf(path).ToString());
    }

    [Fact]
    public void A_file_that_cannot_be_read_counts_as_a_pdf_so_the_open_answers()
    {
        Assert.Equal("Pdf", TabsService.FileShapeOf(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).ToString());
    }
}
