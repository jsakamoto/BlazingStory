using BlazingStory.Abstractions;
using BlazingStory.Addons.BuiltIns.Panel.Controls;
using BlazingStory.Internals.Models;
using BlazingStory.Test.Shared._Fixtures;
using BlazingStory.Types;
using Bunit;
using Microsoft.AspNetCore.Components;
using NSubstitute;

namespace BlazingStory.Addons.BuiltIns.Test.Panel.Controls;

public class ControlsPanelPreviewDecoratorTest
{
    public class Person { }

    private class TestComponent : ComponentBase
    {
        [Parameter] public string? Text { get; set; }

        [Parameter] public IReadOnlyList<Person>? People { get; set; }

        [Parameter] public IReadOnlyList<int>? Numbers { get; set; }
    }

    private static IStory CreateStory(params (string Name, object? Value)[] initialArgs)
    {
        var parameters = typeof(TestComponent).GetProperties().Select(p => new ComponentParameter(typeof(TestComponent), p, XmlDocComment.Dummy));
        var story = Substitute.For<IStory>();
        story.Context.Returns(new StoryContext(parameters.ToArray()));
        foreach (var (name, value) in initialArgs) story.Context.InitArgument(name, value);
        return story;
    }

    /// <summary>Renders the decorator, and returns the function that changes the story and the arguments in the URL.</summary>
    private static Action<IStory, Dictionary<string, string>> RenderDecorator(BunitContext ctx)
    {
        var cut = default(IRenderedComponent<CascadingValue<IStory>>);
        return (story, args) =>
        {
            void SetParameters(ComponentParameterCollectionBuilder<CascadingValue<IStory>> parameters) => parameters
                .Add(p => p.Name, "Story")
                .Add(p => p.Value, story)
                .AddChildContent<CascadingValue<IReadOnlyDictionary<string, string>>>(inner => inner
                    .Add(p => p.Name, "Args")
                    .Add(p => p.Value, args)
                    .AddChildContent<ControlsPanelPreviewDecorator>());
            if (cut is null) cut = ctx.Render<CascadingValue<IStory>>(SetParameters);
            else cut.Render(SetParameters);
        };
    }

    // The items of a custom class cannot be converted from a text, so the preview keeps the list of the story. (issue #179)
    [TestCase("MyApp.Person,MyApp.Person")]
    [TestCase("MyApp.Person,MyApp.Person,(null)")]
    [TestCase("(null),(null)")]
    [TestCase("%28null)")]
    [TestCase("%empty")]
    [TestCase("")]
    public void ListOfObjects_KeepsInitialValue_Test(string text)
    {
        // Given
        using var ctx = new BunitContext();
        var people = new List<Person> { new(), new() };
        var story = CreateStory(("People", people));

        // When
        RenderDecorator(ctx).Invoke(story, new() { ["People"] = text, ["Text"] = "Edited" });

        // Then
        story.Context.Args["People"].IsSameReferenceAs(people);
        story.Context.Args["Text"].Is("Edited");
    }

    [Test]
    public void ListOfNumbers_IsUpdated_Test()
    {
        // Given
        using var ctx = new BunitContext();
        var story = CreateStory(("Numbers", new[] { 1, 2 }));

        // When
        RenderDecorator(ctx).Invoke(story, new() { ["Numbers"] = "3,4,5" });

        // Then
        story.Context.Args["Numbers"].IsInstanceOf<List<int>>().Is(3, 4, 5);
    }

    // A preview frame is reused for other stories, and two stories can have the same arguments in the URL.
    [Test]
    public async Task ArgumentsAreApplied_WhenOnlyTheStoryIsChanged_Test()
    {
        // Given
        using var ctx = new BunitContext();
        var story1 = CreateStory(("Text", "One"));
        var story2 = CreateStory(("Text", "Two"));
        var update = RenderDecorator(ctx);

        // When
        update(story1, new() { ["Text"] = "Edited" });
        update(story2, new() { ["Text"] = "Edited" });

        // Then
        story1.Context.Args["Text"].Is("Edited");
        story2.Context.Args["Text"].Is("Edited");

        // When: go to story 2 without arguments, and come back to story 1, which was reset in the meantime.
        update(story2, []);
        story2.Context.Args["Text"].Is("Two");
        update(story1, []);

        // Then
        story1.Context.Args["Text"].Is("One");

        // When: the same story and the same arguments come again, after something else changed an argument.
        await story1.Context.AddOrUpdateArgumentAsync("Text", "Changed in the frame");
        update(story1, []);

        // Then: it is not reset.
        story1.Context.Args["Text"].Is("Changed in the frame");
    }
}
