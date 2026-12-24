using BlazingStory.Internals.Components.Layouts;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace BlazingStory.Test.Internals.Components.Layouts;

internal class RetryErrorBoundaryTest
{
    private class TestPanel : ComponentBase
    {
        [Parameter] public Func<bool> IsBroken { get; set; } = default!;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            if (this.IsBroken()) throw new InvalidOperationException("Broken panel.");
            builder.AddContent(0, "Working");
        }
    }

    [Test]
    public void ClickRetryButton_ShowsContentAgain_Test()
    {
        // Given
        using var ctx = new BunitContext();
        var broken = true;
        var cut = ctx.Render<RetryErrorBoundary>(parameters => parameters
            .AddChildContent<TestPanel>(panel => panel.Add(p => p.IsBroken, () => broken))
            .Add(p => p.ErrorContent, exception => exception.Message));
        cut.Find(".retry-error-boundary").TextContent.Trim().Is("Broken panel.");

        // When
        broken = false;
        cut.Find("button[title='Retry']").Click();

        // Then
        cut.Markup.Trim().Is("Working");
    }

    [Test]
    public void ChangeRecoverKey_ShowsContentAgain_Test()
    {
        // Given
        using var ctx = new BunitContext();
        var broken = true;
        var cut = ctx.Render<RetryErrorBoundary>(parameters => parameters
            .AddChildContent<TestPanel>(panel => panel.Add(p => p.IsBroken, () => broken))
            .Add(p => p.RecoverKey, "Story 1"));
        broken = false;

        // When, Then
        // A render with the same key must not try again.
        cut.Render(parameters => parameters.Add(p => p.RecoverKey, "Story 1"));
        cut.FindAll(".retry-error-boundary").Count.Is(1);

        cut.Render(parameters => parameters.Add(p => p.RecoverKey, "Story 2"));
        cut.Markup.Trim().Is("Working");
    }
}
