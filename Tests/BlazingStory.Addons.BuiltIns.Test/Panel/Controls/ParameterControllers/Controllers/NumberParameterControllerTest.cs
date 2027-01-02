using BlazingStory.Abstractions;
using BlazingStory.Addons.BuiltIns.Panel.Controls.ParameterControllers;
using BlazingStory.Addons.BuiltIns.Panel.Controls.ParameterControllers.Controllers;
using Bunit;
using Microsoft.AspNetCore.Components;
using NSubstitute;

namespace BlazingStory.Addons.BuiltIns.Test.Panel.Controls.ParameterControllers.Controllers;

public class NumberParameterControllerTest
{
    // An input element of the number type always uses "." as the decimal separator, in any culture.
    [Test, SetCulture("de-DE")]
    public void NumberParameterController_ShowsDecimalWithDot_InCommaDecimalCulture_Test()
    {
        // Given
        using var ctx = new BunitContext();

        // When
        var cut = Render(ctx, value: 3.14, onInput: _ => { });

        // Then
        cut.Find("input[type=number]").GetAttribute("value").Is("3.14");
    }

    [Test, SetCulture("de-DE")]
    public void NumberParameterController_ReportsTypedDecimal_InCommaDecimalCulture_Test()
    {
        // Given
        using var ctx = new BunitContext();
        var reportedValues = new List<object?>();
        var cut = Render(ctx, value: 1.0, onInput: reportedValues.Add);

        // When
        cut.Find("input[type=number]").Input("3.14");

        // Then
        reportedValues.Is([3.14]);
    }

    private static IRenderedComponent<CascadingValue<ParameterControllerContext>> Render(BunitContext ctx, double value, Action<object?> onInput)
    {
        var parameter = Substitute.For<IComponentParameter>();
        parameter.TypeStructure.Returns(new TypeStructure(isNullable: false, isGeneric: false, typeof(double), []));
        var context = new ParameterControllerContext("key", parameter, value, EventCallback.Factory.Create<ParameterInputEventArgs>(new(), args => onInput(args.Value)));

        return ctx.Render<CascadingValue<ParameterControllerContext>>(builder => builder
            .Add(p => p.Value, context)
            .AddChildContent<NumberParameterController>());
    }
}
