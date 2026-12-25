using BlazingStory.Internals.Pages;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using NSubstitute;

namespace BlazingStory.Test.Internals.Pages;

internal class IFrameTest
{
    [Test]
    public async Task Navigation_StaysOnThePreviewPage_Test()
    {
        // Given
        await using var ctx = new Bunit.BunitContext();
        var jsRuntime = Substitute.For<IJSRuntime>();
        jsRuntime
            .InvokeAsync<IJSObjectReference>("import", Arg.Any<object?[]?>())
            .Returns(_ => new ValueTask<IJSObjectReference>(Substitute.For<IJSObjectReference>()));
        ctx.Services.AddScoped(_ => jsRuntime);
        ctx.ComponentFactories.AddStub<BlazingStory.Internals.Components.Router.IdQueryRouter>();
        var navigationManager = ctx.Services.GetRequiredService<NavigationManager>();
        navigationManager.NavigateTo("iframe.html?viewMode=story&id=a");
        ctx.Render<IFrame>();

        // When: links of a story to other pages of the app are followed
        navigationManager.NavigateTo("");
        navigationManager.NavigateTo("counter");

        // Then
        navigationManager.Uri.Is("http://localhost/iframe.html?viewMode=story&id=a");

        // When: the manager window switches the story
        navigationManager.NavigateTo("./iframe.html?viewMode=story&id=b");

        // Then
        navigationManager.Uri.Is("http://localhost/iframe.html?viewMode=story&id=b");
    }
}
