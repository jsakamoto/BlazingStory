using System.ComponentModel;

namespace BlazingStory.Types;

/// <summary>
/// Marks a component class as a stories definition and assigns it a title for navigation.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class StoriesAttribute : Attribute
{
    /// <summary>
    /// Gets or sets the title used to group and display the stories in the navigation tree.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Initializes a new instance of the <see cref="StoriesAttribute"/> class.
    /// </summary>
    /// <param name="title">The title used to group and display the stories.</param>
    public StoriesAttribute(string title)
    {
        this.Title = title;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="StoriesAttribute"/> class.
    /// This constructor is kept only so that assemblies built with older versions keep working.
    /// </summary>
    /// <param name="title">The title used to group and display the stories.</param>
    /// <param name="callerFilePath">This value is ignored.</param>
    [Obsolete("Use the constructor that takes only the title.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public StoriesAttribute(string title, string? callerFilePath) : this(title)
    {
    }
}
