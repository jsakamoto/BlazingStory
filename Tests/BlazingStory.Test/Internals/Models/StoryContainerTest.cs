using BlazingStory.Internals.Models;
using BlazingStory.Test._Fixtures;
using static BlazingStory.Test._Fixtures.TestHelper;

namespace BlazingStory.Test.Internals.Models;

internal class StoryContainerTest
{
    [TestCase(null, "")]
    [TestCase("", "")]
    [TestCase("beta", "beta")]
    [TestCase(" beta ,, stable ,", "beta|stable")]
    [TestCase("beta, beta", "beta")]
    [TestCase("!, beta", "beta")]
    [TestCase("beta, stable, !beta", "stable")]
    public void ResolveTags_with_No_InheritedTags_Test(string? tags, string expected)
    {
        var resolvedTags = StoryContainer.ResolveTags([], tags);
        string.Join('|', resolvedTags).Is(expected);
    }

    [TestCase(null, "beta|new")]
    [TestCase("stable", "beta|new|stable")]
    [TestCase("!beta, stable", "new|stable")]
    [TestCase("new, !experimental", "beta|new")]
    [TestCase("!beta, beta", "new|beta")]
    public void ResolveTags_with_InheritedTags_Test(string? tags, string expected)
    {
        var resolvedTags = StoryContainer.ResolveTags(["beta", "new"], tags);
        string.Join('|', resolvedTags).Is(expected);
    }

    [Test]
    public async Task RegisterStory_InheritsTags_Test()
    {
        // Given
        await using var host = new TestHost();
        var container = new StoryContainer(typeof(object), null, Descriptor("Examples/Button"), host.Services, tags: "beta, new");

        // When
        container.RegisterStory("Default", StoryContext.CreateEmpty(), null, null, EmptyFragment, null);
        container.RegisterStory("Stable", StoryContext.CreateEmpty(), null, null, EmptyFragment, null, tags: "!beta, stable");

        // Then
        container.Tags.Is("beta", "new");
        container.Stories.Select(story => string.Join('|', story.Tags)).Is("beta|new", "new|stable");
    }
}
