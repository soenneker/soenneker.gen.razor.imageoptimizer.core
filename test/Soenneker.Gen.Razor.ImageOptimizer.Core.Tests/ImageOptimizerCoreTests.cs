namespace Soenneker.Gen.Razor.ImageOptimizer.Core.Tests;

public sealed class ImageOptimizerCoreTests
{
    [Test]
    public async System.Threading.Tasks.Task Filters_and_sorts_sources_stably()
    {
        string[] paths = ["z.jpg", "a.PNG", "A.png", "b.svg"];
        await Assert.That(string.Join("|", ImageOptimizerCore.SelectSources(paths, null))).IsEqualTo("a.PNG|A.png|z.jpg");
        await Assert.That(string.Join("|", ImageOptimizerCore.SelectSources(paths, ["svg"]))).IsEqualTo("b.svg");
    }
}
