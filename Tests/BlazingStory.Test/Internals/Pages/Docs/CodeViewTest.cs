using BlazingStory.Internals.Pages.Docs;
using BlazingStory.Test._Fixtures;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace BlazingStory.Test.Internals.Pages.Docs;

internal class CodeViewTest
{
    private static IRenderedComponent<CodeView> RenderCodeView(TestHost host, IJSObjectReference helperModule)
    {
        host.Services.GetRequiredService<IJSRuntime>()
            .InvokeAsync<IJSObjectReference>("import", Arg.Any<object?[]?>())
            .Returns(_ => new ValueTask<IJSObjectReference>(helperModule));
        return host.BunitContext.Render<CodeView>(parameters => parameters
            .Add(p => p.Story, TestHelper.CreateStory<object>(title: "Examples/Test", name: "Default"))
            .Add(p => p.Visible, true)
            .AddCascadingValue<IServiceProvider>(host.Services));
    }

    [Test]
    public async Task ClickCopyButton_Test()
    {
        await using var host = new TestHost();
        var helperModule = Substitute.For<IJSObjectReference>();
        var cut = RenderCodeView(host, helperModule);

        cut.Find(".copy-button").Click();

        cut.WaitForState(() => cut.Find(".copy-button").TextContent.Trim() == "Copied");
        cut.WaitForState(() => cut.Find(".copy-button").TextContent.Trim() == "Copy", TimeSpan.FromSeconds(5));
    }

    [Test]
    public async Task ClickCopyButton_ClipboardIsNotAvailable_KeepsPage_Test()
    {
        await using var host = new TestHost();
        var helperModule = Substitute.For<IJSObjectReference>();
        helperModule.InvokeAsync<IJSVoidResult>("copyTextToClipboard", Arg.Any<object?[]?>()).ThrowsAsync(new JSException("No clipboard."));
        var cut = RenderCodeView(host, helperModule);

        await cut.Find(".copy-button").ClickAsync(new());

        cut.Find(".copy-button").TextContent.Trim().Is("Copy");
    }
}
