namespace BlazingStory.McpServer.ResultTypes;

/// <summary>
/// Represents a summary of a Blazor component with its essential metadata.
/// </summary>
/// <param name="ComponentName">The name of the component.</param>
/// <param name="ComponentType">The full name of the component type, including its namespace.</param>
/// <param name="Summary">A brief description of the component's purpose and functionality.</param>
/// <param name="Tags">The tags of the component, such as "beta" or "experimental".</param>
/// <param name="Obsolete">Whether the component is obsolete, and the message of the attribute.</param>
public record ComponentSummary(string ComponentName, string ComponentType, string Summary, IReadOnlyList<string> Tags, ObsoleteStatus Obsolete);
