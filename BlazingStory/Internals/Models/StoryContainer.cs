using System.Diagnostics.CodeAnalysis;
using BlazingStory.Abstractions;
using BlazingStory.Internals.Services.XmlDocComment;
using BlazingStory.Types;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using static System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes;

namespace BlazingStory.Internals.Models;

/// <summary>
/// Represents a "component", container for stories.
/// </summary>
internal class StoryContainer
{
    [DynamicallyAccessedMembers(All)]
    internal readonly Type TargetComponentType;

    internal readonly string Title;

    internal MarkupString Summary { get; private set; } = default;

    internal readonly List<Story> Stories = new();

    /// <summary>
    /// Gets a navigation path string for this story container (component).<br/>
    /// (ex. "examples-ui-button")
    /// </summary>
    internal readonly string NavigationPath;

    /// <summary>
    /// The type of the layout component to use when displaying these stories.
    /// </summary>
    [DynamicallyAccessedMembers(All)]
    internal readonly Type? Layout;

    /// <summary>
    /// The tags of these stories. Every story in this container inherits them.
    /// </summary>
    internal readonly IReadOnlyList<string> Tags;

    private readonly StoriesRazorDescriptor _StoriesRazorDescriptor;

    private readonly IXmlDocComment _XmlDocComment;

    /// <summary>
    /// Initialize a new instance of <see cref="StoryContainer"/>.
    /// </summary>
    /// <param name="componentType">A type of target UI component in this stories</param>
    /// <param name="layout">A type of the layout component to use when displaying these stories.</param>
    /// <param name="storiesRazorDescriptor">A descriptor of a type of Stories Razor component (..stories.razor) and its <see cref="StoriesAttribute"/>.</param>
    /// <param name="services">A service provider for getting a <see cref="IXmlDocComment"/> service.</param>
    /// <param name="tags">Comma-separated tags of these stories (ex. "beta, experimental").</param>
    public StoryContainer([DynamicallyAccessedMembers(All)] Type componentType, [DynamicallyAccessedMembers(All)] Type? layout, StoriesRazorDescriptor storiesRazorDescriptor, IServiceProvider services, string? tags = null)
    {
        // Put the automatic tag first, so that "!deprecated" in the tags can remove it.
        this.Tags = ResolveTags(componentType.IsDefined(typeof(ObsoleteAttribute), inherit: false) ? ["deprecated"] : [], tags);
        this._StoriesRazorDescriptor = storiesRazorDescriptor ?? throw new ArgumentNullException(nameof(storiesRazorDescriptor));
        this.TargetComponentType = componentType;
        this.Layout = layout;
        this.Title = this._StoriesRazorDescriptor.StoriesAttribute.Title ?? throw new ArgumentNullException(nameof(storiesRazorDescriptor)); ;
        this.NavigationPath = Services.Navigation.NavigationPath.Create(this.Title);
        this._XmlDocComment = services.GetRequiredService<IXmlDocComment>();
    }

    /// <summary>
    /// Applies comma-separated tags to the inherited tags in order. A tag that starts with "!" removes that tag.
    /// </summary>
    /// <param name="inheritedTags">The tags to start from.</param>
    /// <param name="tags">Comma-separated tags (ex. "!beta, stable").</param>
    internal static IReadOnlyList<string> ResolveTags(IEnumerable<string> inheritedTags, string? tags)
    {
        var resolvedTags = new List<string>(inheritedTags);
        foreach (var tag in (tags ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (tag.StartsWith('!')) resolvedTags.Remove(tag[1..]);
            else if (!resolvedTags.Contains(tag)) resolvedTags.Add(tag);
        }
        return resolvedTags;
    }

    internal void RegisterStory(string name, IStoryContext storyContext, [DynamicallyAccessedMembers(All)] Type? storiesLayout, [DynamicallyAccessedMembers(All)] Type? storyLayout, RenderFragment<IStoryContext> renderFragment, RenderFragment? description, string? tags = null)
    {
        var newStory = new Story(this._StoriesRazorDescriptor, this.TargetComponentType, name, storyContext, storiesLayout, storyLayout, renderFragment, description, ResolveTags(this.Tags, tags));
        var index = this.Stories.FindIndex(story => story.Name == name);
        if (index == -1)
        {
            this.Stories.Add(newStory);
        }
        else
        {
            var story = this.Stories[index];
            if (Object.ReferenceEquals(story.RenderFragment, renderFragment) == false)
            {
                this.Stories[index] = newStory;
            }
        }
    }

    /// <summary>
    /// Update summary property text of this parameter by reading a XML document comment file.
    /// </summary>
    internal async ValueTask UpdateSummaryFromXmlDocCommentAsync()
    {
        if (this.TargetComponentType == null) return;
        this.Summary = await this._XmlDocComment.GetSummaryOfTypeAsync(this.TargetComponentType);
    }

}