using BlazingStory.Abstractions;
using BlazingStory.Addons.BuiltIns.Panel.Controls.ParameterControllers;
using BlazingStory.Addons.BuiltIns.Panel.Controls.ParameterControllers.Controllers;
using BlazingStory.Types;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using NSubstitute;

namespace BlazingStory.Addons.BuiltIns.Test.Panel.Controls.ParameterControllers;

/// <summary>
/// Tests for ParameterController component to verify custom fragment routing and context cascading.
/// </summary>
public class ParameterControllerTest
{
    /// <summary>
    /// Verifies that when UserControllerFragment is set, it is rendered instead of built-in controllers.
    /// </summary>
    [Test]
    public void ParameterController_RenderCustomFragment_WhenUserControllerFragmentIsSet()
    {
        // Given
        using var ctx = new BunitContext();

        var customFragmentRendered = false;
        var customFragment = (RenderFragment)(builder =>
        {
            customFragmentRendered = true;
            builder.OpenElement(0, "div");
            builder.AddContent(1, "Custom Fragment");
            builder.CloseElement();
        });

        var parameter = CreateMockParameter(userControllerFragment: customFragment);

        // When
        var cut = ctx.Render<ParameterController>(builder => builder
            .Add(c => c.Key, "test-key")
            .Add(c => c.Parameter, parameter)
            .Add(c => c.Value, "test-value"));

        // Then
        customFragmentRendered.IsTrue("Custom fragment should be rendered when UserControllerFragment is set");
        cut.Markup.Normalize().Is("<div>Custom Fragment</div>", "Custom fragment content should be visible in markup");
    }

    /// <summary>
    /// Verifies that ParameterControllerContext is properly cascaded to the custom fragment.
    /// </summary>
    [Test]
    public void ParameterController_CascadeParameterControllerContext_WhenCustomFragmentIsRendered()
    {
        // Given
        using var ctx = new BunitContext();

        var testKey = "test-param-key";
        var testValue = "test-param-value";
        var capturedContext = default(ParameterControllerContext?);

        var customFragment = (RenderFragment)(builder =>
        {
            // This render fragment captures the cascading ParameterControllerContext
            builder.OpenComponent<CascadingParameterCapture>(0);
            var onContextCaptured =
                EventCallback.Factory.Create<ParameterControllerContext?>(new(), (userCtx) => capturedContext = userCtx);
            builder.AddAttribute(1, "OnContextCaptured", onContextCaptured);
            builder.CloseComponent();
        });

        var parameter = CreateMockParameter(userControllerFragment: customFragment);

        // When
        ctx.Render<ParameterController>(builder => builder
            .Add(c => c.Key, testKey)
            .Add(c => c.Parameter, parameter)
            .Add(c => c.Value, testValue));

        // Then
        capturedContext.IsNotNull("ParameterControllerContext should be cascaded to child components");
        capturedContext.Key.Is(testKey, "Context key should match the passed key");
        capturedContext.Value.Is(testValue, "Context value should match the passed value");
    }

    /// <summary>
    /// Verifies that when UserControllerFragment is null, the built-in TextParameterController is used for string types.
    /// </summary>
    [Test]
    public void ParameterController_RenderBuiltInController_WhenUserControllerFragmentIsNull()
    {
        // Given
        using var ctx = new BunitContext();

        var parameter = CreateMockParameter(primaryType: typeof(string), userControllerFragment: null);

        // When
        var cut = ctx.Render<ParameterController>(builder => builder
            .Add(c => c.Key, "test-key")
            .Add(c => c.Parameter, parameter)
            .Add(c => c.Value, "test-value"));

        // Then
        // TextParameterController should be rendered for string type, which renders a TextArea component
        // Look for the component signature that indicates it was rendered
        var textarea = cut.Find("textarea").IsNotNull("TextArea component should be rendered for string type when custom fragment is null");
        textarea.GetAttribute("value").Is("test-value", "TextArea should have the correct value");
    }

    /// <summary>
    /// Verifies that custom fragment takes precedence over built-in controllers even for types that have built-in support.
    /// </summary>
    [Test]
    public void ParameterController_PreferCustomFragment_OverBuiltInControllerForSupportedTypes()
    {
        // Given
        using var ctx = new BunitContext();

        var customFragment = (RenderFragment)(builder =>
        {
            builder.OpenElement(0, "div");
            builder.AddContent(1, "Custom Boolean Controller");
            builder.CloseElement();
        });

        // Create a bool parameter with a custom fragment
        var parameter = CreateMockParameter(primaryType: typeof(bool), userControllerFragment: customFragment);

        // When
        var cut = ctx.Render<ParameterController>(builder => builder
            .Add(c => c.Key, "test-key")
            .Add(c => c.Parameter, parameter)
            .Add(c => c.Value, true));

        // Then
        cut.Markup.Normalize().Is("<div>Custom Boolean Controller</div>",
            "Custom fragment should take precedence over built-in BoolParameterController");
        cut.FindComponents<BoolParameterController>().Count.Is(0,
            "Built-in BoolParameterController should not be rendered when custom fragment is present");
    }

    /// <summary>
    /// Verifies that the custom fragment can access all context properties needed for user controller implementation.
    /// </summary>
    [Test]
    public async Task ParameterController_ContextContainsAllRequiredProperties()
    {
        // Given
        using var ctx = new BunitContext();

        var testKey = "param-1";
        var testValue = 42;
        var capturedContext = default(ParameterControllerContext?);
        var receivedValue = default(object?);

        var componentInstance = new object();
        var customFragment = (RenderFragment)(builder =>
        {
            builder.OpenComponent<CascadingParameterCapture>(0);
            var onContextCaptured =
                EventCallback.Factory.Create<ParameterControllerContext?>(componentInstance, (userCtx) => capturedContext = userCtx);
            builder.AddAttribute(1, "OnContextCaptured", onContextCaptured);
            builder.CloseComponent();
        });

        var parameter = CreateMockParameter(userControllerFragment: customFragment);

        // When
        ctx.Render<ParameterController>(builder => builder
            .Add(c => c.Key, testKey)
            .Add(c => c.Parameter, parameter)
            .Add(c => c.Value, testValue)
            .Add(c => c.OnInput, args => receivedValue = args.Value));

        // Then
        // Verify the context is available and contains all required properties
        capturedContext.IsNotNull("Context should be available");
        capturedContext.Key.Is(testKey, "Context key should be set");
        capturedContext.Value?.Equals(testValue).IsTrue("Context value should be set");
        capturedContext.Parameter.IsNotNull("Context parameter should be set");
        await capturedContext.OnInput.InvokeAsync(new(43, parameter));
        receivedValue.Is(43, "Context OnInput callback should be the one passed to ParameterController");
    }

    /// <summary>
    /// Verifies that the array editor is used only for the types that it can make a new value of.
    /// </summary>
    [TestCase(typeof(int[]), true)]
    [TestCase(typeof(List<int>), true)]
    [TestCase(typeof(IReadOnlyList<int>), true)]
    [TestCase(typeof(IEnumerable<int>), true)]
    [TestCase(typeof(HashSet<int>), false)]
    [TestCase(typeof(Queue<int>), false)]
    public void ParameterController_RenderArrayEditor_OnlyForListCompatibleTypes(Type type, bool expected)
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<ParameterController>(builder => builder
            .Add(c => c.Key, "test-key")
            .Add(c => c.Parameter, CreateMockParameter(primaryType: type))
            .Add(c => c.Value, null));

        cut.HasComponent<ArrayParameterController>().Is(expected);
    }

    /// <summary>
    /// Verifies that a parameter whose control type is None shows its value as text, without any editing UI.
    /// </summary>
    [Test]
    public void ParameterController_RenderValueAsTextWithoutEditor_WhenControlTypeIsNone()
    {
        // Given
        using var ctx = new BunitContext();
        var parameter = CreateMockParameter(primaryType: typeof(string), control: ControlType.None);

        // When
        var cut = ctx.Render<ParameterController>(builder => builder
            .Add(c => c.Key, "test-key")
            .Add(c => c.Parameter, parameter)
            .Add(c => c.Value, "test-value"));

        // Then
        cut.Markup.Normalize().Is("<span>test-value</span>");
        cut.FindAll("input, textarea, select").Count.Is(0);
    }

    /// <summary>
    /// Verifies that a parameter whose control type is None shows a hyphen when it has no displayable value.
    /// </summary>
    [Test]
    public void ParameterController_RenderHyphen_WhenControlTypeIsNoneAndValueIsNull()
    {
        // Given
        using var ctx = new BunitContext();
        var parameter = CreateMockParameter(primaryType: typeof(string), control: ControlType.None);

        // When
        var cut = ctx.Render<ParameterController>(builder => builder
            .Add(c => c.Key, "test-key")
            .Add(c => c.Parameter, parameter)
            .Add(c => c.Value, null));

        // Then
        cut.Markup.Normalize().Is("<span>-</span>");
    }

    /// <summary>
    /// Verifies that a parameter of a type with no editor shows a hyphen for a delegate value, instead of the delegate type name.
    /// </summary>
    [Test]
    public void ParameterController_RenderHyphen_WhenTypeIsUnsupportedAndValueIsDelegate()
    {
        // Given
        using var ctx = new BunitContext();
        var parameter = CreateMockParameter(primaryType: typeof(Action));

        // When
        var cut = ctx.Render<ParameterController>(builder => builder
            .Add(c => c.Key, "test-key")
            .Add(c => c.Parameter, parameter)
            .Add(c => c.Value, new Action(() => { })));

        // Then
        cut.Markup.Normalize().Is("<span>-</span>");
    }

    /// <summary>
    /// Verifies that the markup of a render fragment is shown even when a component in it injects a service. (issue #177)
    /// </summary>
    [TestCase(ControlType.Default)]
    [TestCase(ControlType.None)]
    public void ParameterController_RenderMarkup_WhenComponentInRenderFragmentInjectsService(ControlType control)
    {
        // Given: NavLink injects NavigationManager.
        using var ctx = new BunitContext();
        var parameter = CreateMockParameter(primaryType: typeof(RenderFragment), control: control);
        RenderFragment value = builder =>
        {
            builder.OpenComponent<NavLink>(0);
            builder.AddAttribute(1, "href", "guide");
            builder.CloseComponent();
        };

        // When
        var cut = ctx.Render<ParameterController>(builder => builder
            .Add(c => c.Key, "test-key")
            .Add(c => c.Parameter, parameter)
            .Add(c => c.Value, value));

        // Then
        var text = control == ControlType.None ? cut.Find("span").TextContent : cut.Find("textarea").GetAttribute("value");
        text.Is("<a href=\"guide\"></a>");
    }

    /// <summary>
    /// Verifies that an exception in a controller stops only that controller, and that the controller tries again when the value changes.
    /// </summary>
    [Test]
    public void ParameterController_ShowErrorAndRecover_WhenControllerThrows()
    {
        // Given
        using var ctx = new BunitContext();
        var shouldThrow = true;
        var customFragment = (RenderFragment)(builder =>
        {
            if (shouldThrow) throw new InvalidOperationException("Broken controller");
            builder.AddContent(0, "Recovered");
        });
        var parameter = CreateMockParameter(userControllerFragment: customFragment);

        // When
        var cut = ctx.Render<ParameterController>(builder => builder
            .Add(c => c.Key, "test-key")
            .Add(c => c.Parameter, parameter)
            .Add(c => c.Value, "value1"));

        // Then
        cut.Find(".parameter-controller-error").GetAttribute("title").Is("Broken controller");

        // When
        shouldThrow = false;
        cut.Render(builder => builder.Add(c => c.Value, "value2"));

        // Then
        cut.Markup.Normalize().Is("Recovered");
    }

    // Helper method to create a mock IComponentParameter
    private static IComponentParameter CreateMockParameter(
        Type? primaryType = null,
        RenderFragment? userControllerFragment = null,
        ControlType control = ControlType.Default)
    {
        primaryType ??= typeof(string);

        var typeStructure = new TypeStructure(isNullable: false, isGeneric: false, primaryType, Array.Empty<Type>());

        var parameter = Substitute.For<IComponentParameter>();
        parameter.Name.Returns("TestParameter");
        parameter.Type.Returns(primaryType);
        parameter.TypeStructure.Returns(typeStructure);
        parameter.Control.Returns(control);
        parameter.UserControllerFragment.Returns(userControllerFragment);
        parameter.Summary.Returns(new MarkupString("Test parameter summary"));
        parameter.Required.Returns(false);
        parameter.DefaultValue.Returns(default(object));

        return parameter;
    }
}

/// <summary>
/// Helper component that captures the cascading ParameterControllerContext for testing purposes.
/// </summary>
internal class CascadingParameterCapture : ComponentBase
{
    [CascadingParameter]
    public ParameterControllerContext? Context { get; set; }

    [Parameter]
    public EventCallback<ParameterControllerContext?> OnContextCaptured { get; set; }

    protected override Task OnInitializedAsync()
    {
        return this.OnContextCaptured.InvokeAsync(this.Context);
    }
}

