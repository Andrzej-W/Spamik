using Spamik.Core.Model;
using SpamikB.Services;

namespace SpamikB.Tests;

internal sealed class PagePlacementTests
{
    private static readonly PageSize DefaultSize = new(600, 640);

    [Test]
    public void Window_is_in_the_middle_until_the_user_moves_it() =>
        Assert.That(
            PagePlacement.Fit(null, DefaultSize, new(1000, 800)), Is.EqualTo(new WindowPlacement(200, 80, 600, 640, false)));

    [Test]
    public void Saved_placement_is_restored()
    {
        var saved = new WindowPlacement(10, 20, 500, 400, false);

        Assert.That(PagePlacement.Fit(saved, DefaultSize, new(1000, 800)), Is.EqualTo(saved));
    }

    [Test]
    public void Window_moves_into_a_smaller_page() =>
        Assert.That(
            PagePlacement.Fit(new WindowPlacement(900, 700, 500, 400, false), DefaultSize, new(700, 450)),
            Is.EqualTo(new WindowPlacement(200, 50, 500, 400, false)));

    [Test]
    public void Window_becomes_smaller_when_the_page_has_no_space_for_it() =>
        Assert.That(
            PagePlacement.Fit(new WindowPlacement(100, 100, 900, 800, false), DefaultSize, new(700, 450)),
            Is.EqualTo(new WindowPlacement(0, 0, 700, 450, false)));

    [TestCase("312px", 312)]
    [TestCase("312.6px", 313)]
    [TestCase("16rem", null)]
    [TestCase("25%", null)]
    [TestCase(null, null)]
    public void Only_sizes_in_pixels_are_read(string? size, double? expected) =>
        Assert.That(PagePlacement.ParsePixels(size), Is.EqualTo(expected));
}
