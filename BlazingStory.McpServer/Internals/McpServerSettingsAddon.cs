using BlazingStory.Addons;

namespace BlazingStory.McpServer.Internals;

/// <summary>
/// Registers the "MCP Server" tab of the settings page.
/// </summary>
internal class McpServerSettingsAddon : IAddon
{
    /// <summary>
    /// Registers the "MCP Server" tab with the provided addon builder. This also runs on every call of an MCP tool.
    /// </summary>
    /// <param name="builder">The addon builder used to register the tab.</param>
    public void Initialize(IAddonBuilder builder)
    {
        builder.AddSettingsTab<McpServerSettingsTab>(order: 100, name: "mcpserver", caption: "MCP Server");
    }
}
