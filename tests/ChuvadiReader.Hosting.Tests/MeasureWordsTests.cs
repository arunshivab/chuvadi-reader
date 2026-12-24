using Xunit;
using Path = System.IO.Path;

namespace ChuvadiReader.Hosting.Tests;

/// <summary>D-263 (2), Windows Test's finding: Measure takes two clicks, not a drag, so its card says so. Arun chose the
/// words (a): "Click two points on the page to measure." Dragging is not added.</summary>
public class MeasureWordsTests
{
    private static string Ui(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "UiSources", .. path]));

    [Fact]
    public void The_measure_card_says_click_two_points()
    {
        var card = Ui("Components", "Cards", "MeasureCard.razor");
        Assert.Contains("Click two points on the page to measure.", card);
        Assert.DoesNotContain("Drag across the page", card);
    }
}
