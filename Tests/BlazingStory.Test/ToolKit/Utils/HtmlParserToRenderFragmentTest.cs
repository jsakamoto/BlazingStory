using System.Globalization;
using BlazingStory.ToolKit.Buttons;
using BlazingStory.ToolKit.Icons;
using BlazingStory.ToolKit.Utils;
using Bunit;
using Microsoft.AspNetCore.Components;

namespace BlazingStory.Test.ToolKit.Utils;

internal class HtmlParserToRenderFragmentTest
{
    private static string Render(string html)
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(html.ToRenderFragment());
        return cut.Markup;
    }

    [Test]
    public void ToRenderFragment_TextOnlyElement_Test()
    {
        Render("<span class=\"a\">Add new</span>")
            .Is("<span class=\"a\">Add new</span>");
    }

    [Test]
    public void ToRenderFragment_NestedElements_Test()
    {
        Render("<div><span>one</span><b>two</b></div>")
            .Is("<div><span>one</span><b>two</b></div>");
    }

    [Test]
    public void ToRenderFragment_TextAfterChildElement_IsKept_Test()
    {
        Render("<span class=\"a\"><i class=\"icon\"></i> Add new</span>")
            .Is("<span class=\"a\"><i class=\"icon\"></i> Add new</span>");
    }

    [Test]
    public void ToRenderFragment_TextBeforeChildElement_IsKept_Test()
    {
        Render("<span>Add new <i class=\"icon\"></i></span>")
            .Is("<span>Add new <i class=\"icon\"></i></span>");
    }

    [Test]
    public void ToRenderFragment_TextBetweenChildElements_IsKept_Test()
    {
        Render("<p><b>Note</b>: read <a href=\"#x\">this</a> first.</p>")
            .Is("<p><b>Note</b>: read <a href=\"#x\">this</a> first.</p>");
    }

    [Test]
    public void ToRenderFragment_TextNextToTopLevelElements_IsKept_Test()
    {
        Render("Some <b>bold</b> and plain")
            .Is("Some <b>bold</b> and plain");
    }

    [Test]
    public void ToRenderFragment_PlainText_IsRenderedAsItIs_Test()
    {
        Render("Fish &amp; Chips")
            .Is("Fish &amp; Chips");
    }

    [Test]
    public void ToRenderFragment_CharacterReferences_AreNotEncodedTwice_Test()
    {
        Render("<a href=\"?a=1&amp;b=2\">Fish &amp; Chips</a>")
            .Is("<a href=\"?a=1&amp;b=2\">Fish &amp; Chips</a>");

        Render("<span><i></i> Fish &amp; Chips &#x8FFD;&#x52A0;</span>")
            .Is("<span><i></i> Fish &amp; Chips &#x8FFD;&#x52A0;</span>");
    }

    [Test]
    public void ToRenderFragment_SpacesInsideElement_AreKept_Test()
    {
        Render("Some<b> bold </b>text")
            .Is("Some<b> bold </b>text");
    }

    [Test]
    public void ToRenderFragment_TextNextToComponent_IsKept_Test()
    {
        Render("<SquareButton>Fish &amp; Chips</SquareButton> Add new")
            .Is(markup => markup.StartsWith("<button ") && markup.EndsWith("Fish &amp; Chips</button> Add new"));
    }

    [Test]
    public void ToRenderFragment_AttributeNamesWithHyphens_AreKept_Test()
    {
        Render("<span><svg aria-hidden=\"true\"><path stroke-width=\"2\" d=\"M8 1V15\"></path></svg> Add new</span>")
            .Is("<span><svg aria-hidden=\"true\"><path stroke-width=\"2\" d=\"M8 1V15\"></path></svg> Add new</span>");
    }

    [Test]
    public void ToRenderFragment_VoidElements_DoNotContainFollowingContent_Test()
    {
        Render("one<br>two <img src=\"a.png\"> <b>three</b>")
            .Is("one<br />two <img src=\"a.png\" /> <b>three</b>");
    }

    [Test]
    public void ToRenderFragment_AttributesWithoutValue_AreKept_Test()
    {
        Render("<b>1</b><button type=\"button\" disabled>Go</button>")
            .Is("<b>1</b><button type=\"button\" disabled=\"\">Go</button>");

        Render("<SquareButton Disabled>Go</SquareButton>")
            .Is(markup => markup.StartsWith("<button ") && markup.Contains(" disabled"));
    }

    [Test]
    public void ToRenderFragment_TagNamesWithHyphens_AreKept_Test()
    {
        Render("<my-element><b>x</b> y</my-element> z")
            .Is("<my-element><b>x</b> y</my-element> z");
    }

    [Test]
    public void ToRenderFragment_Generic_RendersHtml_Test()
    {
        var fragment = (RenderFragment<int>)"<b>Fish &amp; Chips</b> 1".ToRenderFragment(typeof(int));

        using var ctx = new BunitContext();
        ctx.Render(fragment(1)).Markup.Is("<b>Fish &amp; Chips</b> 1");
    }

    [Test]
    public void ToRenderFragment_ContentOfComponent_IsKept_Test()
    {
        Render("<SquareButton>Fish <b>&amp;</b> Chips</SquareButton>")
            .Is(markup => markup.Contains("Fish <b>&amp;</b> Chips</button>"));

        Render("<SquareButton>\n  <ChildContent><b>Fish</b> &amp; Chips</ChildContent>\n</SquareButton>")
            .Is(markup => markup.Contains("<b>Fish</b> &amp; Chips</button>"));
    }

    [Test]
    public void ToRenderFragment_SelfClosingComponents_Test()
    {
        Render("<SvgIcon Type=\"Gear\" /> Add new")
            .Is(markup => markup.Contains("#icon--gear") && markup.EndsWith("</svg> Add new"));

        Render("<SquareButton><SvgIcon Type=\"Gear\" /> Add new</SquareButton>")
            .Is(markup => markup.Contains("#icon--gear") && markup.EndsWith("</svg> Add new</button>"));
    }

    [Test]
    public void ToRenderFragment_ContentOfComponent_IsNotRecreatedByRerendering_Test()
    {
        using var ctx = new BunitContext();
        var button = ctx.Render("<SquareButton><ChildContent><SvgIcon Type=\"Gear\" /></ChildContent></SquareButton>".ToRenderFragment())
            .FindComponent<SquareButton>();
        var icon = button.FindComponent<SvgIcon>().Instance;

        button.Render();

        ReferenceEquals(button.FindComponent<SvgIcon>().Instance, icon).IsTrue();
    }

    [Test]
    public void ToRenderFragment_LessThanSignInText_IsKept_Test()
    {
        Render("<p>x</p> 1 < 2")
            .Is("<p>x</p> 1 < 2");
    }

    [Test]
    public void ToRenderFragment_Comments_AreIgnored_Test()
    {
        Render("<p>x</p><!-- a <b> note --><b>y</b>")
            .Is("<p>x</p><b>y</b>");
    }

    private static AttributeTypesComponent RenderAttributeTypesComponent(string attribute)
    {
        ComponentExtensions.RegisterNamespaces([new("BlazingStory.Test", "ToolKit.Utils")]);
        using var ctx = new BunitContext();
        return ctx.Render($"<AttributeTypesComponent {attribute} />".ToRenderFragment()).FindComponent<AttributeTypesComponent>().Instance;
    }

    // The text is a part of the markup, so "1.5" is the same number also where a comma is the decimal separator, such as in German.
    [TestCase("en-US"), TestCase("de-DE")]
    public void ToRenderFragment_ComponentAttributes_AreConvertedToParameterTypes_Test(string cultureName)
    {
        CultureInfo.CurrentCulture = new(cultureName);

        RenderAttributeTypesComponent("Number=\"5\"").Number.Is(5);
        RenderAttributeTypesComponent("Ratio=\"1.5\"").Ratio.Is(1.5);
        RenderAttributeTypesComponent("Letter=\"x\"").Letter.Is('x');
        RenderAttributeTypesComponent("Enabled=\"true\"").Enabled.IsTrue();
        RenderAttributeTypesComponent("Enabled").Enabled.IsTrue();
        RenderAttributeTypesComponent("Icon=\"Gear\"").Icon.Is(SvgIconType.Gear);
        RenderAttributeTypesComponent("Duration=\"01:02:03\"").Duration.Is(new TimeSpan(1, 2, 3));
        RenderAttributeTypesComponent("Id=\"0f8fad5b-d9cb-469f-a165-70867728950e\"").Id.Is(new Guid("0f8fad5b-d9cb-469f-a165-70867728950e"));
        RenderAttributeTypesComponent("Link=\"./guide\"").Link.Is(new Uri("./guide", UriKind.Relative));
        RenderAttributeTypesComponent("Version=\"1.2.3\"").Version.Is(new Version(1, 2, 3));
    }

    [Test]
    public void ToRenderFragment_ComponentAttributes_NullableAndDateTypes_Test()
    {
        RenderAttributeTypesComponent("NullableNumber=\"5\"").NullableNumber.Is(5);
        RenderAttributeTypesComponent("NullableEnabled").NullableEnabled.Is(true);
        RenderAttributeTypesComponent("Date=\"2026-12-31\"").Date.Is(new DateOnly(2026, 12, 31));
    }

    // "(null)" and "%empty" have a meaning only in the URL of the preview frame, not in an attribute.
    [TestCase("(null)")]
    [TestCase("%empty")]
    public void ToRenderFragment_ComponentAttributes_DoNotUseUrlFormat_Test(string text)
    {
        RenderAttributeTypesComponent($"Text=\"{text}\"").Text.Is(text);
    }
}

public class AttributeTypesComponent : ComponentBase
{
    [Parameter] public string? Text { get; set; }
    [Parameter] public int Number { get; set; }
    [Parameter] public int? NullableNumber { get; set; }
    [Parameter] public double Ratio { get; set; }
    [Parameter] public char Letter { get; set; }
    [Parameter] public bool Enabled { get; set; }
    [Parameter] public bool? NullableEnabled { get; set; }
    [Parameter] public SvgIconType Icon { get; set; }
    [Parameter] public TimeSpan Duration { get; set; }
    [Parameter] public DateOnly Date { get; set; }
    [Parameter] public Guid Id { get; set; }
    [Parameter] public Uri? Link { get; set; }
    [Parameter] public Version? Version { get; set; }
}
