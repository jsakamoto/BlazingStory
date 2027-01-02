using BlazingStory.McpServer.ResultTypes;
using BlazingStory.McpServer.Test._Fixtures;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;

namespace BlazingStory.McpServer.Test;

internal class StoriesToolTest
{
    // An app can map its own Razor components next to Blazing Story.
    [Test]
    public async Task GetComponents_WithAnotherRootComponent_Test()
    {
        await using var host = await McpServerTestHost.StartAsync(configureApp: app => app.MapRazorComponents<OtherRootComponent>());
        await using var client = await host.CreateMcpClientAsync();

        var result = await client.CallToolAsync("getComponents");

        McpServerTestHost.GetStructuredContent<ComponentSummariesResult>(result).Components.Select(c => c.ComponentName).Is(names => names.Contains("AlertBox"));
    }

    [Test]
    public async Task GetComponents_ReturnsTheCatalogedComponentWithItsXmlDocSummary_Test()
    {
        await using var host = await McpServerTestHost.StartAsync();
        await using var client = await host.CreateMcpClientAsync();

        var result = await client.CallToolAsync("getComponents");
        var components = McpServerTestHost.GetStructuredContent<ComponentSummariesResult>(result).Components.ToArray();

        var alertBox = components.Single(c => c.ComponentName == "AlertBox");
        alertBox.ComponentType.Is("BlazingStoryMcpApp1.Components.AlertBox");
        alertBox.Summary.Is("Displays a short, prominent message to the user.");
        alertBox.Tags.Is("beta");
        alertBox.Obsolete.Is(new ObsoleteStatus(false, null));

        // An obsolete component tells its message, which often tells what to use instead.
        components.Single(c => c.ComponentType == "BlazingStoryMcpApp1.Components.LegacyBanner").Obsolete.Is(new ObsoleteStatus(true, "Use the AlertBox component instead."));
    }

    [Test]
    public async Task GetComponentParameters_ReturnsParameterMetadataIncludingOptionsAndRequiredness_Test()
    {
        await using var host = await McpServerTestHost.StartAsync();
        await using var client = await host.CreateMcpClientAsync();

        var result = await client.CallToolAsync("getComponentParameters", new Dictionary<string, object?> { ["componentName"] = "AlertBox" });
        var parameters = McpServerTestHost.GetStructuredContent<ComponentParameterResult>(result).Parameters.ToArray();

        var title = parameters.Single(p => p.Name == "Title");
        title.Required.IsTrue();
        title.Summary.Is("The headline text rendered at the top of the alert.");

        // An enum-typed parameter reports its selectable values so an agent can pick a valid one.
        // The values arrive quoted, the same way they are shown in the "Controls" addon panel.
        var severity = parameters.Single(p => p.Name == "Severity");
        severity.Required.IsFalse();
        severity.ParameterOptions.Is("\"Info\"", "\"Warning\"", "\"Error\"");

        // An obsolete parameter reports it with the message, or with no message when the attribute has none.
        severity.Obsolete.Is(new ObsoleteStatus(false, null));
        parameters.Single(p => p.Name == "Icon").Obsolete.Is(new ObsoleteStatus(true, "Use the Severity parameter instead."));
        parameters.Single(p => p.Name == "Tooltip").Obsolete.Is(new ObsoleteStatus(true, null));
    }

    [Test]
    public async Task GetComponentStories_ReturnsEveryStoryWithItsDescriptionAndCodeSnippet_Test()
    {
        await using var host = await McpServerTestHost.StartAsync();
        await using var client = await host.CreateMcpClientAsync();

        var result = await client.CallToolAsync("getComponentStories", new Dictionary<string, object?> { ["componentName"] = "AlertBox" });
        var stories = McpServerTestHost.GetStructuredContent<ComponentStoriesResult>(result).Stories.ToArray();

        stories.Select(s => s.Name).Is("Info", "Warning");
        stories.All(s => s.Title == "Components/AlertBox").IsTrue();

        var warning = stories.Single(s => s.Name == "Warning");
        warning.Description.Contains("needs the user's attention").IsTrue();
        // The code snippet is the story's markup with the story's arguments applied.
        warning.CodeSnippet.Contains("<AlertBox").IsTrue();
        warning.CodeSnippet.Contains("Warning").IsTrue();
        // A component in the content can inject a service. (issue #177)
        warning.CodeSnippet.Contains("<a href=\"guide\">Read the guide</a>").IsTrue();

        // A story inherits the tags of its component, and "!" removes an inherited one.
        stories.Single(s => s.Name == "Info").Tags.Is("beta");
        warning.Tags.Is("stable");
    }

    // Two components in different namespaces can have the same name.
    [TestCase("BlazingStoryMcpApp1.Components.LegacyBanner", "Text", "Default")]
    [TestCase("BlazingStoryMcpApp1.Components.Admin.LegacyBanner", "Message", "Admin Default")]
    public async Task GetComponentParametersAndStories_ByFullTypeName_Test(string fullTypeName, string expectedParameter, string expectedStory)
    {
        await using var host = await McpServerTestHost.StartAsync();
        await using var client = await host.CreateMcpClientAsync();
        var arguments = new Dictionary<string, object?> { ["componentName"] = fullTypeName };

        var parameters = await client.CallToolAsync("getComponentParameters", arguments);
        McpServerTestHost.GetStructuredContent<ComponentParameterResult>(parameters).Parameters.Select(p => p.Name).Is(expectedParameter);

        var stories = await client.CallToolAsync("getComponentStories", arguments);
        McpServerTestHost.GetStructuredContent<ComponentStoriesResult>(stories).Stories.Select(s => s.Name).Is(expectedStory);
    }

    [Test]
    public async Task GetComponentParameters_ForAnUnknownComponent_ReportsAToolError_Test()
    {
        await using var host = await McpServerTestHost.StartAsync();
        await using var client = await host.CreateMcpClientAsync();

        var result = await client.CallToolAsync("getComponentParameters", new Dictionary<string, object?> { ["componentName"] = "NoSuchComponent" });

        (result.IsError ?? false).IsTrue();
        result.Content.OfType<ModelContextProtocol.Protocol.TextContentBlock>()
            .Any(block => block.Text.Contains("NoSuchComponent")).IsTrue();
    }
}

// It is not a nested class, because Blazor finds only the exported types of an assembly.
[Route("/other")]
public class OtherRootComponent : ComponentBase { }
