using BlazingStory.Abstractions;
using BlazingStory.Addons.BuiltIns.Panel.Controls.ParameterControllers;
using BlazingStory.Addons.BuiltIns.Panel.Controls.ParameterControllers.Controllers;
using BlazingStory.Test.Shared._Fixtures.Components;
using BlazingStory.ToolKit.Utils;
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

    private static (IRenderedComponent<CascadingValue<ParameterControllerContext>> Cut, Func<object?> GetReportedValue) Render<TCollection>(BunitContext ctx, object? value)
    {
        var reportedValue = default(object?);
        var parameter = Substitute.For<IComponentParameter>();
        parameter.TypeStructure.Returns(TypeUtility.ExtractTypeStructure(typeof(TCollection)));
        var parameterContext = new ParameterControllerContext("items", parameter, value, EventCallback.Factory.Create<ParameterInputEventArgs>(new(), args => reportedValue = args.Value));
        var cut = ctx.Render<CascadingValue<ParameterControllerContext>>(parameters => parameters
            .Add(p => p.Value, parameterContext)
            .AddChildContent<ArrayParameterController>());
        return (cut, () => reportedValue);
    }

    [Test]
    public void ArrayParameterController_ToggleBoolItem_Test()
    {
        using var ctx = new BunitContext();
        var (cut, getReportedValue) = Render<bool[]>(ctx, new[] { false, false });

        cut.FindAll("input[type=checkbox]")[1].Change(true);

        getReportedValue().IsInstanceOf<bool[]>().Is(false, true);
    }

    [Test]
    public void ArrayParameterController_AddAndRemoveItem_Test()
    {
        using var ctx = new BunitContext();
        var (cut, getReportedValue) = Render<IReadOnlyList<string>>(ctx, new List<string> { "a", "b" });
        cut.Find(".array-header span").TextContent.Is("string[] [2]");

        cut.Find(".array-header button").Click();
        getReportedValue().IsInstanceOf<List<string>>().Is("a", "b", "");

        cut.FindAll(".array-item button")[0].Click();
        getReportedValue().IsInstanceOf<List<string>>().Is("b", "");
    }

    [Test]
    public void ArrayParameterController_SetEmptyArray_Test()
    {
        using var ctx = new BunitContext();
        var (cut, getReportedValue) = Render<DayOfWeek[]>(ctx, Unknown.Value);

        cut.Find("button").Click();

        getReportedValue().IsInstanceOf<DayOfWeek[]>().Length.Is(0);
    }

    // The type code of an enum is the one of its underlying type, so an enum also looks like a number.
    [Test]
    public void ArrayParameterController_SelectEnumItem_Test()
    {
        using var ctx = new BunitContext();
        var (cut, getReportedValue) = Render<DayOfWeek[]>(ctx, new[] { DayOfWeek.Monday });
        cut.FindAll("input[type=number]").Count.Is(0);

        cut.Find("select").Change("Friday");

        getReportedValue().IsInstanceOf<DayOfWeek[]>().Is(DayOfWeek.Friday);
    }
}
