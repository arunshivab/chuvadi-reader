using Xunit;
using Path = System.IO.Path;

namespace ChuvadiReader.Hosting.Tests;

/// <summary>D-264 (1), Windows Test: in Mark, Del or Backspace removes the selected mark (Ctrl+Z brings it back), never
/// while the focus is in a text box or field. The keys are read by reader.js after its text-field guard; the Reader
/// removes the mark with an undo step, as the card's Delete does.</summary>
public class MarkDeleteKeyTests
{
    private static string Ui(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "UiSources", .. path]));

    private static string ReaderJs()
    {
        var here = AppContext.BaseDirectory;
        var root = Path.GetFullPath(Path.Combine(here, "..", "..", "..", "..", ".."));
        return File.ReadAllText(Path.Combine(root, "src", "ChuvadiReader.Ui", "wwwroot", "js", "reader.js"));
    }

    [Fact]
    public void Delete_and_Backspace_reach_the_Reader_only_after_the_text_field_guard()
    {
        var js = ReaderJs();
        var guard = js.IndexOf("if (tag === 'INPUT' || tag === 'TEXTAREA' || (e.target && e.target.isContentEditable)) return;", StringComparison.Ordinal);
        var focus = js.IndexOf("if (at === 'INPUT' || at === 'TEXTAREA') return;", StringComparison.Ordinal);
        var del = js.IndexOf("(e.key === 'Delete' || e.key === 'Backspace') && document.querySelector('.mk-layer .sel')", StringComparison.Ordinal);
        Assert.True(guard > 0 && focus > 0 && del > 0, "the guard or the Delete key is missing");
        Assert.True(del > guard && del > focus, "Delete must be read after the text-field guard, so Backspace still edits a text box");
        Assert.Contains("invoke('DeleteSelectedMark')", js[del..(del + 200)]);
    }

    [Fact]
    public void The_Reader_removes_the_selected_mark_with_an_undo_step()
    {
        var razor = Ui("Pages", "Reader.razor");
        var at = razor.IndexOf("public void DeleteSelectedMark()", StringComparison.Ordinal);
        Assert.True(at > 0);
        var body = razor[at..(at + 600)];
        Assert.Contains("if (!_markup) return;", body);
        Assert.Contains("MkSnap(); RemoveSelectedText();", body);
        Assert.Contains("MkSnap(); RemoveSelectedShape();", body);
        Assert.Contains("MkSnap(); RemoveSelectedImage();", body);
        Assert.Contains("[JSInvokable]", razor[(at - 300)..at]);
    }
}
