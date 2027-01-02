using System.Linq.Expressions;
using System.Web;
using BlazingStory.Internals.Components.Layouts;
using BlazingStory.Internals.Components.Preview;
using BlazingStory.Test._Fixtures;
using BlazingStory.ToolKit.Utils;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using NSubstitute;

namespace BlazingStory.Test.Internals.Components.Preview;

internal class PreviewFrameTest
{
    public class Person { }

    public class TestComponent : ComponentBase
    {
        [Parameter] public string? Text { get; set; }

        [Parameter] public int Number { get; set; }

        [Parameter] public IReadOnlyList<Person>? People { get; set; }

        [Parameter] public IReadOnlyList<int>? Numbers { get; set; }

        [Parameter] public List<string?>? Texts { get; set; }

        [Parameter] public int?[]? NullableNumbers { get; set; }

        [Parameter] public RenderFragment? ChildContent { get; set; }
    }

    private static BunitContext CreateBunitContext()
    {
        var jsRuntime = Substitute.For<IJSRuntime>();
        jsRuntime
            .InvokeAsync<IJSObjectReference>("import", Arg.Any<object?[]?>())
            .Returns(_ => new ValueTask<IJSObjectReference>(Substitute.For<IJSObjectReference>()));
        var ctx = new BunitContext();
        ctx.Services.AddScoped(_ => jsRuntime);
        ctx.ComponentFactories.AddStub<PooledIFrame>();
        return ctx;
    }

    /// <summary>Returns the arguments in the URL of the preview frame after the given changes.</summary>
    private static async Task<IReadOnlyDictionary<string, string>> GetArgsInUrlAsync(Dictionary<string, object?> initialArgs, Dictionary<string, object?> changes, string? defaultText = null)
    {
        using var ctx = CreateBunitContext();

        var story = TestHelper.CreateStory<TestComponent>(title: "Examples/Test", name: "Default");
        story.Context.Parameters.Single(p => p.Name == nameof(TestComponent.Text)).DefaultValue = defaultText;
        foreach (var (name, value) in initialArgs) story.Context.InitArgument(name, value);
        await story.Context.ResetArgumentsAsync();
        foreach (var (name, value) in changes) await story.Context.AddOrUpdateArgumentAsync(name, value);

        var cut = ctx.Render<PreviewFrame>(parameters => parameters
            .Add(p => p.Story, story)
            .Add(p => p.Args, story.Context.Args));
        var query = cut.Instance.CurrentPreviewFrameUrl.Split('?')[1];
        return UriParameterKit.DecodeKeyValues(HttpUtility.ParseQueryString(query)["args"]);
    }

    [Test]
    public async Task Url_HasOnlyChangedArguments_Test()
    {
        // Given
        RenderFragment childContent = builder => builder.AddContent(0, "Hello");
        var initialArgs = new Dictionary<string, object?>
        {
            ["Number"] = 1,
            ["People"] = new List<Person> { new(), new() },
            ["Numbers"] = new[] { 1, 2 },
            ["ChildContent"] = childContent,
        };

        // When, Then: nothing is changed.
        (await GetArgsInUrlAsync(initialArgs, [], defaultText: "Default")).Count.Is(0);

        // When, Then: two of them are changed.
        var args = await GetArgsInUrlAsync(initialArgs, new() { ["Number"] = 2, ["Text"] = null }, defaultText: "Default");
        args.OrderBy(arg => arg.Key).Select(arg => $"{arg.Key}={arg.Value}").Is("Number=2", "Text=(null)");

        // When, Then: the values are the same as the initial values, but they are other instances.
        args = await GetArgsInUrlAsync(initialArgs, new() { ["Numbers"] = new List<int> { 1, 2 }, ["ChildContent"] = "Hello" }, defaultText: "Default");
        args.Count.Is(0);
    }

    // The canvas page has no story when the URL has the ID of a story that does not exist. The preview frame then shows that it was not found.
    [Test]
    public void Url_WithoutStory_Test()
    {
        using var ctx = CreateBunitContext();

        var cut = ctx.Render<PreviewFrame>(parameters => parameters.Add(p => p.Id, "unknown--story").Add(p => p.ViewMode, "story"));

        cut.Instance.CurrentPreviewFrameUrl.Is("./iframe.html?viewMode=story&id=unknown--story&args=&globals=");
    }

    [Test]
    public async Task Url_HasArgumentWithoutInitialValue_Test()
    {
        var args = await GetArgsInUrlAsync([], new() { ["Text"] = null, ["Number"] = 0 });
        args.OrderBy(arg => arg.Key).Select(arg => $"{arg.Key}={arg.Value}").Is("Number=0", "Text=(null)");
    }

    private static IEnumerable<TestCaseData> GetCollections()
    {
        static TestCaseData Case<T>(string name, Expression<Func<TestComponent, IEnumerable<T>?>> _, params T[] items) => new TestCaseData(name, items.Cast<object?>().ToArray()).SetArgDisplayNames(name, $"[{string.Join("|", items.Select(i => i?.ToString() ?? "null"))}]");
        yield return Case(nameof(TestComponent.Numbers), c => c.Numbers, 1, 2);
        yield return Case(nameof(TestComponent.Numbers), c => c.Numbers, 1);
        yield return Case<int>(nameof(TestComponent.Numbers), c => c.Numbers);
        yield return Case<string?>(nameof(TestComponent.Texts), c => c.Texts);
        yield return Case<string?>(nameof(TestComponent.Texts), c => c.Texts, "");
        yield return Case<string?>(nameof(TestComponent.Texts), c => c.Texts, "", "");
        yield return Case<string?>(nameof(TestComponent.Texts), c => c.Texts, null, "a");
        yield return Case<string?>(nameof(TestComponent.Texts), c => c.Texts, new string?[] { null });
        yield return Case<string?>(nameof(TestComponent.Texts), c => c.Texts, "a,b", "%25", "%2c", "%28", "%empty", "%");
        yield return Case<string?>(nameof(TestComponent.Texts), c => c.Texts, "%empty");
        yield return Case<int?>(nameof(TestComponent.NullableNumbers), c => c.NullableNumbers, new int?[] { null });
        yield return Case<int?>(nameof(TestComponent.NullableNumbers), c => c.NullableNumbers, 1, null);
        yield return Case<int?>(nameof(TestComponent.NullableNumbers), c => c.NullableNumbers);
    }

    // The preview frame has to get the same items as the ones on the Controls panel.
    [TestCaseSource(nameof(GetCollections))]
    public async Task Collection_RoundTrip_Test(string name, object?[] items)
    {
        // Given
        var parameter = TestHelper.CreateStory<TestComponent>().Context.Parameters.Single(p => p.Name == name);

        // When
        var args = await GetArgsInUrlAsync([], new() { [name] = items });
        TypeUtility.TryConvertType(parameter.TypeStructure, args[name], out var converted).IsTrue();

        // Then
        converted.IsInstanceOf<System.Collections.IEnumerable>().Cast<object?>().Is(items);
    }
}
