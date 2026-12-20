using BlazingStory.Abstractions;
using BlazingStory.Addons.BuiltIns.Panel.Controls.ParameterControllers;
using BlazingStory.Addons.BuiltIns.Panel.Controls.ParameterControllers.Controllers;
using BlazingStory.ToolKit.Utils;
using BlazingStory.Types;
using Bunit;
using Microsoft.AspNetCore.Components;
using NSubstitute;

namespace BlazingStory.Addons.BuiltIns.Test.Panel.Controls.ParameterControllers.Controllers;

public class NullableEditorTest
{
    private int _SetValueCount;

    private readonly List<object?> _InputValues = [];

    [SetUp]
    public void SetUp()
    {
        // NUnit shares one instance of this class among the tests.
        this._SetValueCount = 0;
        this._InputValues.Clear();
    }

    /// <summary>
    /// Verifies that the set button is shown instead of the editor when the parameter has no value yet, and that the button asks for a value.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public void NullableEditor_RenderSetButton_WhenValueIsUnknown(bool isNullable)
    {
        // Given
        using var ctx = new BunitContext();
        var cut = this.Render(ctx, isNullable, Unknown.Value);

        // When
        cut.Find("button").Click();

        // Then
        cut.Find("button").TextContent.Trim().Is("Set value");
        cut.FindAll(".editor").Count.Is(0);
        cut.FindAll("input[type=radio]").Count.Is(0);
        this._SetValueCount.Is(1);
    }

    /// <summary>
    /// Verifies that the set button is shown when a parameter of a non-nullable type has a null value.
    /// </summary>
    [Test]
    public void NullableEditor_RenderSetButton_WhenNonNullableValueIsNull()
    {
        // Given
        using var ctx = new BunitContext();

        // When
        var cut = this.Render(ctx, isNullable: false, value: null);

        // Then
        cut.Find("button").TextContent.Trim().Is("Set value");
        cut.FindAll(".editor").Count.Is(0);
    }

    /// <summary>
    /// Verifies that only the editor is shown, with no radio buttons, for a parameter of a non-nullable type.
    /// </summary>
    [Test]
    public void NullableEditor_RenderEditorOnly_WhenNonNullable()
    {
        // Given
        using var ctx = new BunitContext();

        // When
        var cut = this.Render(ctx, isNullable: false, value: 1);

        // Then
        cut.Markup.Normalize().Is("<span class=\"editor\"></span>");
    }

    /// <summary>
    /// Verifies that the "null" radio button is checked for a null value, and that selecting the other radio button asks for a value.
    /// </summary>
    [Test]
    public void NullableEditor_CheckNullRadio_And_SetValue_WhenNullableValueIsNull()
    {
        // Given
        using var ctx = new BunitContext();
        var cut = this.Render(ctx, isNullable: true, value: null);
        var radios = cut.FindAll("input[type=radio]");
        radios.Count.Is(2);
        radios[0].HasAttribute("checked").IsTrue();
        radios[1].HasAttribute("checked").IsFalse();
        cut.FindAll(".input-value .editor").Count.Is(1);

        // When
        radios[1].Change(true);

        // Then
        this._SetValueCount.Is(1);
        this._InputValues.Count.Is(0);
    }

    /// <summary>
    /// Verifies that the value radio button is checked for a non-null value, and that selecting the "null" radio button reports null.
    /// </summary>
    [Test]
    public void NullableEditor_CheckValueRadio_And_ReportNull_WhenNullableHasValue()
    {
        // Given
        using var ctx = new BunitContext();
        var cut = this.Render(ctx, isNullable: true, value: 1);
        var radios = cut.FindAll("input[type=radio]");
        radios[0].HasAttribute("checked").IsFalse();
        radios[1].HasAttribute("checked").IsTrue();

        // When
        radios[0].Change(true);

        // Then
        this._InputValues.Is([null]);
        this._SetValueCount.Is(0);
    }

    private IRenderedComponent<CascadingValue<ParameterControllerContext>> Render(BunitContext ctx, bool isNullable, object? value)
    {
        var parameter = Substitute.For<IComponentParameter>();
        parameter.TypeStructure.Returns(new TypeStructure(isNullable, isGeneric: false, typeof(int), []));
        var onInput = EventCallback.Factory.Create<ParameterInputEventArgs>(new(), args => this._InputValues.Add(args.Value));
        var context = new ParameterControllerContext("key", parameter, value, onInput);

        return ctx.Render<CascadingValue<ParameterControllerContext>>(builder => builder
            .Add(p => p.Value, context)
            .AddChildContent<NullableEditor>(editor => editor
                .Add(p => p.SetButtonText, "Set value")
                .Add(p => p.OnSetValue, () => this._SetValueCount++)
                .AddChildContent("<span class=\"editor\"></span>")));
    }
}
