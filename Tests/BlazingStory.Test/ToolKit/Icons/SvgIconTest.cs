using BlazingStory.ToolKit.Icons;
using Bunit;

namespace BlazingStory.Test.ToolKit.Icons;

internal class SvgIconTest
{
    // In Turkish, the lower case of "I" is not "i".
    [Test]
    [SetCulture("tr-TR")]
    public void Render_OnTurkishCulture_Test()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<SvgIcon>(parameters => parameters.Add(p => p.Type, SvgIconType.CircleInfo));
        cut.Find("use").GetAttribute("href").Is("#icon--circleinfo");
    }
}
