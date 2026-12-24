using ChuvadiReader.Core.Documents;
using Xunit;

namespace ChuvadiReader.Tests;

/// <summary>D-264 (2), Windows Test: Excel's Copy all keeps copying everything the file holds, hidden rows, columns and
/// sheets included, and its message says that hidden parts were copied. A workbook with nothing hidden says what it
/// always said.</summary>
public sealed class CopyAllHiddenTests
{
    private static WorkbookView Load(string name) =>
        new XlsxViewService { Culture = System.Globalization.CultureInfo.GetCultureInfo("en-IN") }
            .Load(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Office", name));

    [Fact]
    public void Copy_all_takes_the_hidden_parts_and_says_so()
    {
        var book = Load("layout.xlsx");
        var text = book.ToText();
        Assert.Contains("in a hidden row", text);
        Assert.Contains("in a hidden column", text);
        Assert.Contains("Secret", text);   // a hidden sheet's name, with its cells
        Assert.True(book.HasHiddenParts);
        Assert.Equal(WorkbookView.CopiedAllWithHidden, book.CopiedAllMessage);
        Assert.Equal("Copied all text, hidden rows, columns and sheets included", book.CopiedAllMessage);
    }

    [Fact]
    public void A_workbook_with_nothing_hidden_says_copied_all_text()
    {
        var book = new WorkbookView([new SheetView("Plain", 1, 1, 1, 1, [], new Dictionary<int, double>(), 0, 0)]);
        Assert.False(book.HasHiddenParts);
        Assert.Equal("Copied all text", book.CopiedAllMessage);
    }
}
