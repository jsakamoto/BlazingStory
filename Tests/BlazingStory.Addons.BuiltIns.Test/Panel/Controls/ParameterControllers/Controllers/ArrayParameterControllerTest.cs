using BlazingStory.Abstractions;
using BlazingStory.Addons.BuiltIns.Panel.Controls.ParameterControllers;
using BlazingStory.Addons.BuiltIns.Panel.Controls.ParameterControllers.Controllers;
using BlazingStory.Test.Shared._Fixtures.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using NSubstitute;

namespace BlazingStory.Addons.BuiltIns.Test.Panel.Controls.ParameterControllers.Controllers;

public class ArrayParameterControllerTest
{
    [Test]
    public void ArrayParameterController_Render_IntArray_ShowsNumberInputs_Test()
    {
        // Given
        using var ctx = new BunitContext();
        var parameter = SampleComponent.CreateComponentParameter(nameof(SampleComponent.Numbers));
        var parameterContext = new ParameterControllerContext("numbers", parameter, new[] { 1, 2, 3 }, EventCallback.Factory.Create<ParameterInputEventArgs>(new(), _ => { }));

        // When
        var cut = ctx.Render<CascadingValue<ParameterControllerContext>>(parameters => parameters
            .Add(p => p.Value, parameterContext)
            .AddChildContent<ArrayParameterController>());

        // Then
        cut.FindAll("input[type='number']").Count.Is(3);
    }

    [Test, SetCulture("de-DE")]
    public void ArrayParameterController_ShowsAndReportsDecimal_InCommaDecimalCulture_Test()
    {
        // Given
        using var ctx = new BunitContext();
        var reportedValue = default(object?);
        var parameter = Substitute.For<IComponentParameter>();
        parameter.TypeStructure.Returns(new TypeStructure(isNullable: false, isGeneric: false, typeof(double[]), []));
        var parameterContext = new ParameterControllerContext("numbers", parameter, new[] { 1.5, 2.5 }, EventCallback.Factory.Create<ParameterInputEventArgs>(new(), args => reportedValue = args.Value));

        // When
        var cut = ctx.Render<CascadingValue<ParameterControllerContext>>(parameters => parameters
            .Add(p => p.Value, parameterContext)
            .AddChildContent<ArrayParameterController>());

        // Then
        cut.FindAll("input[type=number]").Select(input => input.GetAttribute("value")).Is("1.5", "2.5");

        // When
        cut.FindAll("input[type=number]")[1].Input("3.14");

        // Then
        reportedValue.IsInstanceOf<double[]>().Is(1.5, 3.14);
    }
}
