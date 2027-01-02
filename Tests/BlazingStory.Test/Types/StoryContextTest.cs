using BlazingStory.Internals.Services;
using BlazingStory.Test.Shared._Fixtures;
using BlazingStory.Test.Shared._Fixtures.Components;
using BlazingStory.Types;

namespace BlazingStory.Test.Types;

internal class StoryContextTest
{
    [Test]
    public void GetParameterCount_Test()
    {
        // Given
        var parameters = ParameterExtractor.GetParametersFromComponentType(typeof(SampleComponent), XmlDocComment.Dummy);
        var context = new StoryContext(parameters);

        // When
        var parameterCount = context.GetNoEventParameterCount();

        // Then
        parameterCount.Is(6);
    }

    [Test]
    public async Task ResetArguments_SubscribersSeeInitialValues_Test()
    {
        // Given
        var context = new StoryContext(ParameterExtractor.GetParametersFromComponentType(typeof(SampleComponent), XmlDocComment.Dummy));
        context.InitArgument("Number", 1);
        await context.AddOrUpdateArgumentAsync("Number", 2);
        var numbers = new List<object?>();
        context.ArgumentsReset += () => { numbers.Add(context.Args.GetValueOrDefault("Number")); return default; };
        context.ArgumentChanged += () => { numbers.Add(context.Args.GetValueOrDefault("Number")); return default; };

        // When
        await context.ResetArgumentsAsync();

        // Then
        numbers.Is(1, 1);
    }
}
