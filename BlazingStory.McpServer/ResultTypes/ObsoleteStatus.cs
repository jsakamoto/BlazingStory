namespace BlazingStory.McpServer.ResultTypes;

/// <summary>
/// Represents whether a component or a parameter is marked as obsolete with the <see cref="ObsoleteAttribute"/>.
/// </summary>
/// <param name="IsObsolete">Indicates whether it is obsolete. An obsolete one should not be used in new code.</param>
/// <param name="Message">The message of the attribute, which often tells what to use instead. It is <see langword="null"/> when it is not obsolete or when the attribute has no message.</param>
public record ObsoleteStatus(bool IsObsolete, string? Message)
{
    internal static ObsoleteStatus From(ObsoleteAttribute? attribute) => attribute is null ? new(false, null) : new(true, string.IsNullOrEmpty(attribute.Message) ? null : attribute.Message);
}
