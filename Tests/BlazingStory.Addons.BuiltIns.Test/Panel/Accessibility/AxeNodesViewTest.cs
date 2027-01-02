using BlazingStory.Addons.BuiltIns.Panel.Accessibility;
using BlazingStory.Addons.BuiltIns.Panel.Accessibility.Axe;
using BlazingStory.ToolKit.Views;
using Bunit;

namespace BlazingStory.Addons.BuiltIns.Test.Panel.Accessibility;

public class AxeNodesViewTest
{
    private static NodeResult[] CreateNodes(int count) => [.. Enumerable.Range(1, count).Select(n => new NodeResult { Html = $"<i>{n}</i>", Target = [$"#node{n}"] })];

    [Test]
    public void SelectedNodeIsGone_SelectsFirstNode_Test()
    {
        // Given
        using var ctx = new BunitContext();
        ctx.ComponentFactories.AddStub<CodeBlock>();
        var cut = ctx.Render<AxeNodesView>(parameters => parameters.Add(p => p.Nodes, CreateNodes(3)));
        cut.FindAll(".node-item")[2].Click();
        cut.Find(".selectors .selector").TextContent.Is("#node3");

        // When / Then: a new scan keeps the selection while that node exists.
        cut.Render(parameters => parameters.Add(p => p.Nodes, CreateNodes(3)));
        cut.Find(".selectors .selector").TextContent.Is("#node3");

        // When / Then
        cut.Render(parameters => parameters.Add(p => p.Nodes, CreateNodes(1)));
        cut.Find(".selectors .selector").TextContent.Is("#node1");
        cut.FindAll(".node-item.active").Count.Is(1);
    }
}
