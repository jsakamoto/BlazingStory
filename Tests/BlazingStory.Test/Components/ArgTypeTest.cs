using System.Linq.Expressions;
using BlazingStory.Abstractions;
using BlazingStory.Components;
using BlazingStory.Internals.Models;
using BlazingStory.Internals.Services;
using BlazingStory.Test._Fixtures;
using BlazingStory.Types;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace BlazingStory.Test.Components;

internal class ArgTypeTest
{
    public class TestComponent : ComponentBase
    {
        [Parameter] public string? Text { get; set; }

        [Parameter] public string? Color { get; set; }

        [Parameter] public string? Date { get; set; }

        [Parameter] public double Number { get; set; }

        [Parameter] public decimal? NullableNumber { get; set; }

        [Parameter] public DayOfWeek Day { get; set; }

        [Parameter] public int[]? Items { get; set; }

        [Parameter] public List<int>? OtherItems { get; set; }
    }

    private static void AddArgType<TParameter>(RenderTreeBuilder builder, Expression<Func<TestComponent, TParameter>> parameter, object? defaultValue)
    {
        builder.OpenComponent<ArgType<TestComponent, TParameter>>(0);
        builder.AddAttribute(1, "For", parameter);
        builder.AddAttribute(2, "DefaultValue", defaultValue);
        builder.CloseComponent();
    }

    private static RenderFragment Arg<TParameter>(Expression<Func<TestComponent, TParameter>> parameter, TParameter value) => builder =>
    {
        builder.OpenComponent<Arg<TestComponent, TParameter>>(0);
        builder.AddAttribute(1, "For", parameter);
        builder.AddAttribute(2, "Value", value);
        builder.CloseComponent();
    };

    private static void AddStory(RenderTreeBuilder builder, string name, RenderFragment? arguments = null)
    {
        builder.OpenComponent<Story<TestComponent>>(0);
        builder.AddAttribute(1, "Name", name);
        builder.AddAttribute(2, "Arguments", arguments);
        builder.AddAttribute(3, "Template", TestHelper.EmptyFragment);
        builder.CloseComponent();
    }

    /// <summary>Renders the content of a Stories component as StoriesRazorDetector does, and registers the stories to the store.</summary>
    private static IRenderedComponent<IComponent> RenderStories(TestHost host, StoriesStore storiesStore, RenderFragment content)
    {
        var renderTree = host.BunitContext.RenderTree;
        renderTree.Add<CascadingValue<IServiceProvider>>(p => p.Add(_ => _.Value, host.Services));
        renderTree.Add<CascadingValue<StoriesStore>>(p => p.Add(_ => _.Value, storiesStore));
        renderTree.Add<CascadingValue<StoriesRazorDescriptor>>(p => p.Add(_ => _.Value, TestHelper.Descriptor("Examples/Test")));
        return host.BunitContext.Render(builder =>
        {
            builder.OpenComponent<Stories<TestComponent>>(0);
            builder.AddAttribute(1, "ChildContent", content);
            builder.CloseComponent();
        });
    }

    private static IStoryContext GetContext(StoriesStore storiesStore, string name) => storiesStore.EnumAllStories().Single(story => story.Name == name).Context;

    private static string Dump(IStoryContext context) => string.Join(", ", context.Args.OrderBy(arg => arg.Key).Select(arg => $"{arg.Key}={arg.Value ?? "(null)"}"));

    [TestCase(true)]
    [TestCase(false)]
    public async Task DefaultValue_IsInTheArgumentsFromTheStart_Test(bool argTypeIsBeforeStories)
    {
        // Given
        await using var host = new TestHost();
        var storiesStore = new StoriesStore();

        // When
        RenderStories(host, storiesStore, builder =>
        {
            if (argTypeIsBeforeStories) AddArgType(builder, _ => _.Text, "Default");
            AddStory(builder, "NoArgs");
            AddStory(builder, "WithOtherArg", Arg(_ => _.Color, "red"));
            AddStory(builder, "WithArg", Arg(_ => _.Text, "Arg"));
            AddStory(builder, "WithNullArg", Arg(_ => _.Text, null));
            if (!argTypeIsBeforeStories) AddArgType(builder, _ => _.Text, "Default");
        });

        // Then: <Arg> wins over DefaultValue, even when its value is null.
        var expected = new Dictionary<string, string>
        {
            ["NoArgs"] = "Text=Default",
            ["WithOtherArg"] = "Color=red, Text=Default",
            ["WithArg"] = "Text=Arg",
            ["WithNullArg"] = "Text=(null)",
        };
        foreach (var (name, args) in expected) Dump(GetContext(storiesStore, name)).Is(args);

        // When: edit the arguments, and reset them.
        foreach (var name in expected.Keys)
        {
            var context = GetContext(storiesStore, name);
            await context.AddOrUpdateArgumentAsync("Text", "Edited");
            await context.ResetArgumentsAsync();
        }

        // Then: they are the same as at the start.
        foreach (var (name, args) in expected) Dump(GetContext(storiesStore, name)).Is(args);
    }

    [Test]
    public async Task DefaultValue_DoesNotOverwriteEditedArguments_WhenTheStoryIsRenderedAgain_Test()
    {
        // Given
        await using var host = new TestHost();
        var storiesStore = new StoriesStore();
        var cut = RenderStories(host, storiesStore, builder =>
        {
            AddArgType(builder, _ => _.Text, "Default");
            AddArgType(builder, _ => _.Color, "blue");
            AddStory(builder, "NoArgs");
        });
        var context = GetContext(storiesStore, "NoArgs");
        Dump(context).Is("Color=blue, Text=Default");
        await context.AddOrUpdateArgumentAsync("Text", "Edited");
        await context.AddOrUpdateArgumentAsync("Color", null);

        // When
        var story = cut.FindComponent<Story<TestComponent>>();
        var renderCount = story.RenderCount;
        story.Render();

        // Then
        (story.RenderCount > renderCount).IsTrue();
        Dump(context).Is("Color=(null), Text=Edited");
    }

    // ArgType.DefaultValue is an object, so the compiler does not convert a value such as 5 to the type of a double parameter.
    [Test, SetCulture("de-DE")]
    public async Task DefaultValue_IsConvertedToTheParameterType_Test()
    {
        // Given
        await using var host = new TestHost();
        var storiesStore = new StoriesStore();

        // When
        RenderStories(host, storiesStore, builder =>
        {
            AddArgType(builder, _ => _.Text, 123);
            AddArgType(builder, _ => _.Number, 5);
            AddArgType(builder, _ => _.NullableNumber, 1.5);
            AddArgType(builder, _ => _.Day, "Friday");
            AddArgType(builder, _ => _.Color, new Guid("6f9619ff-8b86-d011-b42d-00c04fc964ff"));
            AddArgType(builder, _ => _.Date, new DateOnly(2027, 1, 2));
            AddArgType(builder, _ => _.Items, "1,2");
            AddStory(builder, "NoArgs");
        });

        // Then
        var args = GetContext(storiesStore, "NoArgs").Args;
        args["Text"].Is("123");
        args["Number"].Is(5.0);
        args["NullableNumber"].Is(1.5m);
        args["Day"].Is(DayOfWeek.Friday);
        args["Color"].Is("6f9619ff-8b86-d011-b42d-00c04fc964ff");
        args["Date"].Is("01/02/2027");
        args["Items"].IsInstanceOf<int[]>().Is(1, 2);
    }

    [Test]
    public async Task DefaultValue_IsKeptAsIs_WhenItCannotBeConverted_Test()
    {
        // Given
        await using var host = new TestHost();
        var storiesStore = new StoriesStore();
        var items = new List<int> { 1, 2 };

        // When
        RenderStories(host, storiesStore, builder =>
        {
            AddArgType(builder, _ => _.Number, "abc");
            AddArgType(builder, _ => _.NullableNumber, 1.5m);
            AddArgType(builder, _ => _.Items, items);
            AddArgType(builder, _ => _.OtherItems, "1,abc");
            AddStory(builder, "NoArgs");
        });

        // Then
        var args = GetContext(storiesStore, "NoArgs").Args;
        args["Number"].Is("abc");
        args["NullableNumber"].Is(1.5m);
        args["Items"].IsSameReferenceAs(items);
        args["OtherItems"].Is("1,abc");
    }
}
