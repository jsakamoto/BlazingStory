using BlazingStory.ToolKit.Styles;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using NSubstitute;

namespace BlazingStory.Test.ToolKit.Styles;

internal class ImportStyleSheetTest
{
    private static (BunitContext Context, IJSObjectReference Module, IJSObjectReference StyleSheet) CreateContext()
    {
        var styleSheet = Substitute.For<IJSObjectReference>();
        var module = Substitute.For<IJSObjectReference>();
        module.InvokeAsync<IJSObjectReference>("importStyleSheet", Arg.Any<object?[]?>()).Returns(_ => new ValueTask<IJSObjectReference>(styleSheet));
        var jsRuntime = Substitute.For<IJSRuntime>();
        jsRuntime.InvokeAsync<IJSObjectReference>("import", Arg.Any<object?[]?>()).Returns(_ => new ValueTask<IJSObjectReference>(module));

        var ctx = new BunitContext();
        ctx.Services.AddScoped(_ => jsRuntime);
        return (ctx, module, styleSheet);
    }

    [TestCase(null)]
    [TestCase("")]
    public void HrefBecomesEmpty_RemovesStyleSheet_Test(string? href)
    {
        // Given
        var (ctx, module, styleSheet) = CreateContext();
        using var _ = ctx;
        var cut = ctx.Render<ImportStyleSheet>(parameters => parameters.Add(p => p.Href, "a.css"));
        styleSheet.DidNotReceive().InvokeAsync<IJSVoidResult>("dispose", Arg.Any<object?[]?>());

        // When
        cut.Render(parameters => parameters.Add(p => p.Href, href));

        // Then
        styleSheet.Received(1).InvokeAsync<IJSVoidResult>("dispose", Arg.Any<object?[]?>());
        module.Received(1).InvokeAsync<IJSObjectReference>("importStyleSheet", Arg.Any<object?[]?>());
    }

    [Test]
    public async Task Dispose_ReleasesModule_Test()
    {
        // Given
        var (ctx, module, styleSheet) = CreateContext();
        using var _ = ctx;
        ctx.Render<ImportStyleSheet>(parameters => parameters.Add(p => p.Href, "a.css"));

        // When
        await ctx.DisposeComponentsAsync();

        // Then
        await styleSheet.Received(1).InvokeAsync<IJSVoidResult>("dispose", Arg.Any<object?[]?>());
        await module.Received(1).DisposeAsync();
    }
}
