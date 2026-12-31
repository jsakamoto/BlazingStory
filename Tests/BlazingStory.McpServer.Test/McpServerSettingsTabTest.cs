using BlazingStory.Addons;
using BlazingStory.Internals.Services;
using BlazingStory.McpServer.Internals;
using Bunit;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace BlazingStory.McpServer.Test;

internal class McpServerSettingsTabTest
{
    /// <summary>
    /// Starts an app with the given endpoints. The endpoints are available as a service only after the app starts.
    /// </summary>
    private static async ValueTask<WebApplication> StartAppAsync(Action<WebApplication> mapEndpoints)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddBlazingStoryMcpServer();
        var app = builder.Build();
        mapEndpoints(app);
        await app.StartAsync();
        return app;
    }

    private static BunitContext CreateBunitContext(WebApplication app)
    {
        var ctx = new BunitContext();
        ctx.Services.AddSingleton(app.Services.GetRequiredService<EndpointDataSource>());
        return ctx;
    }

    /// <summary>
    /// Creates the services that Blazing Story cascades to its pages, with the given helper JavaScript module.
    /// </summary>
    private static ServiceProvider CreateBlazingStoryServices(IJSObjectReference helperModule)
    {
        var jsRuntime = Substitute.For<IJSRuntime>();
        jsRuntime.InvokeAsync<IJSObjectReference>("import", Arg.Any<object?[]?>()).Returns(_ => ValueTask.FromResult(helperModule));
        return new ServiceCollection().AddSingleton(jsRuntime).AddScoped<HelperScript>().BuildServiceProvider();
    }

    private static async ValueTask<string> GetUrlAsync(Action<WebApplication> mapEndpoints)
    {
        await using var app = await StartAppAsync(mapEndpoints);
        await using var ctx = CreateBunitContext(app);
        return ctx.Render<McpServerSettingsTab>().Find(".mcp-server-url code").TextContent;
    }

    [Test]
    public async Task ShowsUrlOfMcpServer_Test()
    {
        (await GetUrlAsync(app => app.MapBlazingStoryMcp())).Is("http://localhost/mcp/blazingstory");
        (await GetUrlAsync(app => app.MapBlazingStoryMcp("/custom/mcp"))).Is("http://localhost/custom/mcp");
        (await GetUrlAsync(app => app.MapGroup("/group").MapBlazingStoryMcp())).Is("http://localhost/group/mcp/blazingstory");
    }

    [Test]
    public async Task AnotherMcpServerIsMapped_ShowsUrlOfBlazingStoryOne_Test()
    {
        (await GetUrlAsync(app => { app.MapMcp("another"); app.MapBlazingStoryMcp(); })).Is("http://localhost/mcp/blazingstory");
    }

    [Test]
    public async Task McpServerIsNotMapped_ShowsHowToMapIt_Test()
    {
        // Given
        await using var app = await StartAppAsync(app => app.MapGet("/", () => "Hello"));
        await using var ctx = CreateBunitContext(app);

        // When
        var cut = ctx.Render<McpServerSettingsTab>();

        // Then
        cut.FindAll(".mcp-server-url").Count.Is(0);
        cut.Markup.Contains("app.MapBlazingStoryMcp()").IsTrue();
    }

    [Test]
    public async Task ClickCopyButton_CopiesUrl_Test()
    {
        // Given
        await using var app = await StartAppAsync(app => app.MapBlazingStoryMcp());
        await using var ctx = CreateBunitContext(app);
        var helperModule = Substitute.For<IJSObjectReference>();
        await using var services = CreateBlazingStoryServices(helperModule);
        var cut = ctx.Render<McpServerSettingsTab>(p => p.AddCascadingValue<IServiceProvider>(services));
        cut.Find(".copy-button").TextContent.Trim().Is("Copy");

        // When
        cut.Find(".copy-button").Click();

        // Then
        cut.WaitForState(() => cut.Find(".copy-button").TextContent.Trim() == "Copied");
        await helperModule.Received(1).InvokeAsync<IJSVoidResult>("copyTextToClipboard", Arg.Is<object?[]?>(args => args!.Single()!.Equals("http://localhost/mcp/blazingstory")));
        cut.WaitForState(() => cut.Find(".copy-button").TextContent.Trim() == "Copy", TimeSpan.FromSeconds(5));
    }

    [Test]
    public async Task ClickCopyButton_ClipboardIsNotAvailable_KeepsPage_Test()
    {
        // Given
        await using var app = await StartAppAsync(app => app.MapBlazingStoryMcp());
        await using var ctx = CreateBunitContext(app);
        var helperModule = Substitute.For<IJSObjectReference>();
        helperModule.InvokeAsync<IJSVoidResult>("copyTextToClipboard", Arg.Any<object?[]?>()).ThrowsAsync(new JSException("No clipboard."));
        await using var services = CreateBlazingStoryServices(helperModule);
        var cut = ctx.Render<McpServerSettingsTab>(p => p.AddCascadingValue<IServiceProvider>(services));

        // When
        await cut.Find(".copy-button").ClickAsync(new());

        // Then
        cut.Find(".copy-button").TextContent.Trim().Is("Copy");
    }

    [Test]
    public void AddBlazingStoryMcpServer_CalledTwice_RegistersAddonOnce_Test()
    {
        var services = new ServiceCollection();
        services.AddBlazingStoryMcpServer();
        services.AddBlazingStoryMcpServer();
        services.Count(service => service.ServiceType == typeof(IAddon)).Is(1);
    }
}
