namespace BlazingStory.Addons;

/// <summary>
/// Represents an addon that can register toolbar content, panels, preview decorators, item labels, and settings tabs.
/// </summary>
public interface IAddon
{
    /// <summary>
    /// Registers the addon's components with the provided <see cref="IAddonBuilder"/>.
    /// </summary>
    /// <param name="builder">The builder used to register addon components.</param>
    void Initialize(IAddonBuilder builder);
}
